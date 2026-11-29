using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Palworld.Sync.Application.Data;
using Tools.Api.Modules.Palworld.Sync.Application.Ports;

namespace Tools.Api.Modules.Palworld.Sync.Application.Usecases;

// Recharge le catalogue Palworld depuis les fichiers de l'extracteur (pak du client Steam).
//
// Tous les fichiers sont lus avant la moindre écriture, puis tout se joue dans une seule
// transaction. **Un fichier vide interrompt la synchronisation** : sans ce garde-fou, un pals.json
// vide supprimerait toutes les espèces, et tout ce qui en dépend par cascade.
//
// L'ordre n'est pas négociable :
// - le catalogue d'objets d'abord : les drops et les offres des marchands y résolvent leur objet ;
// - les compétences obsolètes ne sont supprimées qu'après les Pals, dont les liaisons ont été
//   réécrites entre-temps ;
// - les combinaisons fixes après les Pals : elles désignent les espèces par leur `pal.id` à jour.
public sealed class SyncPalworldUseCase(
    UseCaseAuthorizer authorizer,
    IPalworldSyncDataProvider dataProvider,
    IPalworldCatalogueSyncRepository repository,
    ITransactionManager transactionManager,
    ILogger<SyncPalworldUseCase> logger) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.Tech;
    protected override ModuleCode? RequiredModule => ModuleCode.Palworld;

    public async Task<PalworldGlobalSyncReport> Execute()
    {
        var items = Guard(await dataProvider.FetchItems(), "items.json");
        var elements = Guard(await dataProvider.FetchElements(), "elements.json");
        var workSuitabilities = Guard(await dataProvider.FetchWorkSuitabilities(), "work_suitability.json");
        var workPriorities = Guard(await dataProvider.FetchWorkPriorities(), "work_priority.json");
        var skills = Guard(await dataProvider.FetchSkills(), "skills.json");
        var passiveSkills = await dataProvider.FetchDisplayablePassiveSkills() is { } displayable
            ? Guard(displayable, "passive_skills.json")
            : null;
        var pals = Guard(await dataProvider.FetchPals(), "pals.json");
        var breedingExceptions = Guard(await dataProvider.FetchBreedingExceptions(), "breeding.json");
        var merchants = Guard(await dataProvider.FetchMerchants(), "merchants.json");

        await using var transaction = await transactionManager.BeginAsync();

        var itemIdBySlugUpper = await SyncItems(items);
        var (elementReport, elementIdByPalElementType) = await SyncElements(elements);
        var (workSuitabilityReport, workSuitabilityIdBySlug) = await SyncWorkSuitabilities(workSuitabilities);
        var workPriorityReport = await SyncWorkPriorities(workPriorities, workSuitabilityIdBySlug);
        var (skillReport, skillIdBySlug) = await CreateOrUpdateSkills(skills, elementIdByPalElementType);
        var passiveSkillReport = passiveSkills is null
            ? new PalworldSyncReport(0, 0, 0)
            : await SyncPassiveSkills(passiveSkills);
        var palReport = await SyncPals(pals, elementIdByPalElementType, workSuitabilityIdBySlug, skillIdBySlug);
        skillReport = skillReport with { Deleted = await DeleteStaleSkills(skills) };
        var breedingReport = await SyncBreedingExceptions(breedingExceptions);
        var merchantReport = await SyncMerchants(merchants, itemIdBySlugUpper);

        await transaction.CommitAsync();

        return new PalworldGlobalSyncReport(
            elementReport, workSuitabilityReport, workPriorityReport, skillReport, passiveSkillReport, palReport,
            breedingReport, merchantReport);
    }

    private static List<T> Guard<T>(List<T> rows, string fileName) =>
        rows.Count > 0
            ? rows
            : throw AppException.Unavailable(
                "PALWORLD_ASSET_EMPTY",
                $"Le fichier {fileName} ne contient aucune entrée : synchronisation interrompue.");

    // Upsert seul, jamais de suppression : un objet disparu d'une extraction ne doit pas casser les
    // drops et les offres qui le référencent. Clé en majuscules : « egg » côté marchand, « Egg » au
    // catalogue.
    private async Task<Dictionary<string, long>> SyncItems(List<ItemSyncData> items)
    {
        var itemIdBySlugUpper = new Dictionary<string, long>();
        foreach (var item in items)
        {
            var id = await repository.UpsertItem(item);
            itemIdBySlugUpper.TryAdd(item.Slug.ToUpperInvariant(), id);
        }

        logger.LogInformation("Synchronisation Palworld, objets : {Count} upsert", itemIdBySlugUpper.Count);
        return itemIdBySlugUpper;
    }

    // Rend les identifiants par EPalElementType : le vocabulaire des Pals et des compétences.
    private async Task<(PalworldSyncReport, Dictionary<string, long>)> SyncElements(List<ElementSyncData> elements)
    {
        var currentByCode = (await repository.FindAllElements()).ToDictionary(element => element.ExternalCode);
        var externalCodes = elements.Select(element => element.ExternalCode).ToHashSet();
        var idByPalElementType = new Dictionary<string, long>();
        int created = 0, updated = 0, deleted = 0;

        foreach (var element in elements)
        {
            long id;
            if (currentByCode.TryGetValue(element.ExternalCode, out var existing))
            {
                id = existing.Id;
                if (existing.Code != element.Code || existing.Name != element.Name || existing.IconUrl != element.IconUrl)
                {
                    await repository.UpdateElement(existing.Id, element);
                    updated++;
                }
            }
            else
            {
                id = await repository.InsertElement(element);
                created++;
            }

            if (element.PalElementType is not null) idByPalElementType[element.PalElementType] = id;
        }

        foreach (var current in currentByCode.Values.Where(current => !externalCodes.Contains(current.ExternalCode)))
        {
            await repository.DeleteElement(current.Id);
            deleted++;
        }

        return (new PalworldSyncReport(created, updated, deleted), idByPalElementType);
    }

    // Rapprochées par external_code (« 03 »), stable, et non par slug, qui a déjà changé de format.
    private async Task<(PalworldSyncReport, Dictionary<string, long>)> SyncWorkSuitabilities(
        List<WorkSuitabilitySyncData> workSuitabilities)
    {
        var currentByCode = (await repository.FindAllWorkSuitabilities()).ToDictionary(ws => ws.ExternalCode);
        var externalCodes = workSuitabilities.Select(ws => ws.ExternalCode).ToHashSet();
        var idBySlug = new Dictionary<string, long>();
        int created = 0, updated = 0, deleted = 0;

        foreach (var workSuitability in workSuitabilities)
        {
            long id;
            if (currentByCode.TryGetValue(workSuitability.ExternalCode, out var existing))
            {
                id = existing.Id;
                if (existing.Slug != workSuitability.Slug || existing.Name != workSuitability.Name
                    || existing.IconUrl != workSuitability.IconUrl)
                {
                    await repository.UpdateWorkSuitability(existing.Id, workSuitability);
                    updated++;
                }
            }
            else
            {
                id = await repository.InsertWorkSuitability(workSuitability);
                created++;
            }

            if (workSuitability.Slug is not null) idBySlug[workSuitability.Slug] = id;
        }

        foreach (var current in currentByCode.Values.Where(current => !externalCodes.Contains(current.ExternalCode)))
        {
            await repository.DeleteWorkSuitability(current.Id);
            deleted++;
        }

        return (new PalworldSyncReport(created, updated, deleted), idBySlug);
    }

    private async Task<PalworldSyncReport> SyncWorkPriorities(
        List<WorkPrioritySyncData> workPriorities,
        Dictionary<string, long> workSuitabilityIdBySlug)
    {
        var currentByCode = (await repository.FindAllWorkPriorities()).ToDictionary(wp => wp.Code);
        var externalCodes = workPriorities.Select(wp => wp.Code).ToHashSet();
        int created = 0, updated = 0, deleted = 0;

        foreach (var workPriority in workPriorities)
        {
            long? workSuitabilityId = workPriority.WorkSuitabilitySlug is { } slug
                && workSuitabilityIdBySlug.TryGetValue(slug, out var wsId)
                    ? wsId
                    : null;

            if (!currentByCode.TryGetValue(workPriority.Code, out var existing))
            {
                await repository.InsertWorkPriority(workPriority, workSuitabilityId);
                created++;
                continue;
            }

            if (existing.Name != workPriority.Name || existing.IconUrl != workPriority.IconUrl
                || existing.WorkSuitabilityId != workSuitabilityId || existing.Priority != workPriority.Priority)
            {
                await repository.UpdateWorkPriority(existing.Id, workPriority, workSuitabilityId);
                updated++;
            }
        }

        foreach (var current in currentByCode.Values.Where(current => !externalCodes.Contains(current.Code)))
        {
            await repository.DeleteWorkPriority(current.Id);
            deleted++;
        }

        return new PalworldSyncReport(created, updated, deleted);
    }

    // Création et mise à jour seulement : les suppressions attendent DeleteStaleSkills.
    private async Task<(PalworldSyncReport, Dictionary<string, long>)> CreateOrUpdateSkills(
        List<SkillSyncData> skills,
        Dictionary<string, long> elementIdByPalElementType)
    {
        var currentBySlug = (await repository.FindAllSkills()).ToDictionary(skill => skill.Slug);
        var idBySlug = new Dictionary<string, long>();
        int created = 0, updated = 0;

        foreach (var skill in skills)
        {
            long? elementId = skill.ElementExternalCode is { } code
                && elementIdByPalElementType.TryGetValue(code, out var id)
                    ? id
                    : null;

            if (!currentBySlug.TryGetValue(skill.Slug, out var existing))
            {
                var newId = await repository.InsertSkill(skill, elementId);
                idBySlug[skill.Slug] = newId;
                await repository.UpsertSkillSource(newId, skill);
                created++;
                continue;
            }

            idBySlug[skill.Slug] = existing.Id;
            if (existing.Category != skill.Category || existing.Name != skill.Name || existing.IconUrl != skill.IconUrl
                || existing.ElementId != elementId || existing.Cooldown != skill.Cooldown || existing.Power != skill.Power
                || existing.StatusEffect != skill.StatusEffect || existing.Description != skill.Description)
            {
                await repository.UpdateSkill(existing.Id, skill, elementId);
                updated++;
            }

            await repository.UpsertSkillSource(existing.Id, skill);
        }

        return (new PalworldSyncReport(created, updated, 0), idBySlug);
    }

    private async Task<int> DeleteStaleSkills(List<SkillSyncData> skills)
    {
        var externalSlugs = skills.Select(skill => skill.Slug).ToHashSet();
        var deleted = 0;

        foreach (var current in (await repository.FindAllSkills()).Where(current => !externalSlugs.Contains(current.Slug)))
        {
            await repository.DeleteSkill(current.Id);
            deleted++;
        }

        return deleted;
    }

    private async Task<PalworldSyncReport> SyncPassiveSkills(List<PassiveSkillSyncData> passiveSkills)
    {
        var currentIds = (await repository.FindAllPassiveSkillIds()).ToHashSet();
        var externalIds = new HashSet<string>();
        int created = 0, updated = 0, deleted = 0;

        foreach (var passiveSkill in passiveSkills)
        {
            externalIds.Add(passiveSkill.Id);
            if (currentIds.Contains(passiveSkill.Id)) updated++;
            else created++;
            await repository.UpsertPassiveSkill(passiveSkill);
        }

        foreach (var currentId in currentIds.Where(id => !externalIds.Contains(id)))
        {
            await repository.DeletePassiveSkill(currentId);
            deleted++;
        }

        return new PalworldSyncReport(created, updated, deleted);
    }

    // Rapprochés par tribe sans tenir compte de la casse : « BluePlatypus » (pak) et « Blueplatypus »
    // (ancien scraper) sont le même Pal.
    private async Task<PalworldSyncReport> SyncPals(
        List<PalSyncData> pals,
        Dictionary<string, long> elementIdByPalElementType,
        Dictionary<string, long> workSuitabilityIdBySlug,
        Dictionary<string, long> skillIdBySlug)
    {
        var currentByTribeUpper = (await repository.FindAllPals()).ToDictionary(pal => pal.Tribe.ToUpperInvariant());
        var externalTribesUpper = pals.Select(pal => pal.Tribe.ToUpperInvariant()).ToHashSet();
        var palIdByTribeUpper = new Dictionary<string, long>();
        int created = 0, updated = 0, deleted = 0;

        foreach (var pal in pals)
        {
            var tribeUpper = pal.Tribe.ToUpperInvariant();
            if (currentByTribeUpper.TryGetValue(tribeUpper, out var existing))
            {
                palIdByTribeUpper[tribeUpper] = existing.Id;
                if (HasChanged(existing, pal))
                {
                    await repository.UpdatePal(existing.Id, pal);
                    updated++;
                }
            }
            else
            {
                palIdByTribeUpper[tribeUpper] = await repository.InsertPal(pal);
                created++;
            }

            await repository.UpsertPalSource(palIdByTribeUpper[tribeUpper], pal);
        }

        var deletedTribes = new List<string>();
        foreach (var current in currentByTribeUpper.Values.Where(current => !externalTribesUpper.Contains(current.Tribe.ToUpperInvariant())))
        {
            await repository.DeletePal(current.Id);
            deletedTribes.Add(current.Tribe);
            deleted++;
        }

        // À surveiller : si ces listes enflent, la clé tribe a changé de format côté extracteur.
        var createdTribes = pals.Where(pal => !currentByTribeUpper.ContainsKey(pal.Tribe.ToUpperInvariant())).Select(pal => pal.Tribe);
        logger.LogInformation(
            "Synchronisation Palworld, Pals : {Created} créés {CreatedTribes}, {Deleted} supprimés {DeletedTribes}",
            created, createdTribes, deleted, deletedTribes);

        await repository.DeleteAllPalChildren();
        foreach (var pal in pals)
        {
            if (!palIdByTribeUpper.TryGetValue(pal.Tribe.ToUpperInvariant(), out var palId)) continue;

            await repository.SavePalElements(palId, pal, elementIdByPalElementType);
            await repository.SavePalWorkSuitabilities(palId, pal, workSuitabilityIdBySlug);
            await repository.SavePalActiveSkills(palId, pal, skillIdBySlug);
            await repository.SavePalPassiveSkills(palId, pal);
            await repository.SavePalDrops(palId, pal);
        }

        return new PalworldSyncReport(created, updated, deleted);
    }

    private static bool HasChanged(PalRef existing, PalSyncData pal) =>
        existing.PaldexIndex != pal.PaldexIndex
        || existing.Name != pal.Name
        || existing.Size != pal.Size
        || existing.Rarity != pal.Rarity
        || existing.BaseHp != pal.BaseHp
        || existing.BaseAttack != pal.BaseAttack
        || existing.BaseDefense != pal.BaseDefense
        || existing.BaseWorkSpeed != pal.BaseWorkSpeed
        || existing.BaseSupport != pal.BaseSupport
        || existing.RunSpeed != pal.RunSpeed
        || existing.RideSprintSpeed != pal.RideSprintSpeed
        || existing.CaptureRateCorrect != pal.CaptureRateCorrect
        || existing.MaleProbability != pal.MaleProbability
        || existing.CombiRank != pal.CombiRank
        || existing.CombiDuplicatePriority != pal.CombiDuplicatePriority
        || existing.IgnoreCombi != pal.IgnoreCombi
        || existing.Price != pal.Price
        || existing.BestWorkSuitabilityLabel != pal.BestWorkSuitabilityLabel
        || existing.ImageUrl != pal.ImageUrl
        || existing.Description != pal.Description;

    // breeding.json référence quelques espèces absentes du pak (WindChimes, WindChimes_Ice) et porte
    // au moins un doublon exact : ces lignes sont comptées et ignorées, pas bloquantes.
    private async Task<BreedingExceptionSyncReport> SyncBreedingExceptions(List<BreedingExceptionSyncData> exceptions)
    {
        var palIdByTribeUpper = new Dictionary<string, long>();
        foreach (var pal in await repository.FindAllPals())
        {
            palIdByTribeUpper.TryAdd(pal.Tribe.ToUpperInvariant(), pal.Id);
        }

        await repository.DeleteAllBreedingExceptions();

        var seen = new HashSet<string>();
        int inserted = 0, skipped = 0;
        foreach (var exception in exceptions)
        {
            if (!TryResolve(exception.ParentATribe, out var parentAId)
                || !TryResolve(exception.ParentBTribe, out var parentBId)
                || !TryResolve(exception.ChildTribe, out var childId))
            {
                logger.LogWarning("Combinaison Palworld ignorée, espèce introuvable dans le catalogue : {Exception}", exception);
                skipped++;
                continue;
            }

            var key = $"{parentAId}|{exception.ParentAGenderCode}|{parentBId}|{exception.ParentBGenderCode}";
            if (!seen.Add(key))
            {
                skipped++;
                continue;
            }

            if (await repository.InsertBreedingException(
                    parentAId, exception.ParentAGenderCode, parentBId, exception.ParentBGenderCode, childId))
            {
                inserted++;
            }
            else
            {
                skipped++;
            }
        }

        logger.LogInformation("Synchronisation Palworld, combinaisons : {Inserted} insérées, {Skipped} ignorées", inserted, skipped);
        return new BreedingExceptionSyncReport(inserted, skipped);

        bool TryResolve(string? tribe, out long id)
        {
            id = 0;
            return tribe is not null && palIdByTribeUpper.TryGetValue(tribe.ToUpperInvariant(), out id);
        }
    }

    private async Task<MerchantSyncReport> SyncMerchants(List<MerchantSyncData> merchants, Dictionary<string, long> itemIdBySlugUpper)
    {
        int merchantsSynced = 0, offersSynced = 0, offersSkipped = 0;

        foreach (var merchant in merchants)
        {
            var merchantId = await repository.UpsertMerchant(merchant);
            merchantsSynced++;
            await repository.DeleteMerchantOffers(merchantId);

            foreach (var offer in merchant.Offers)
            {
                if (offer.ItemSlug is null || !itemIdBySlugUpper.TryGetValue(offer.ItemSlug.ToUpperInvariant(), out var itemId))
                {
                    logger.LogWarning(
                        "Offre de marchand Palworld ignorée, objet introuvable dans le catalogue : marchand={Merchant} objet={Item}",
                        merchant.ExternalId, offer.ItemSlug);
                    offersSkipped++;
                    continue;
                }

                if (await repository.InsertMerchantOffer(merchantId, itemId, offer)) offersSynced++;
                else offersSkipped++;
            }
        }

        var merchantsDeleted = await repository.DeleteMerchantsNotIn(merchants.Select(merchant => merchant.ExternalId).ToHashSet());
        logger.LogInformation(
            "Synchronisation Palworld, marchands : {Merchants} marchands, {Offers} offres, {Skipped} offres ignorées, {Deleted} marchands supprimés",
            merchantsSynced, offersSynced, offersSkipped, merchantsDeleted);

        return new MerchantSyncReport(merchantsSynced, merchantsDeleted, offersSynced, offersSkipped);
    }
}

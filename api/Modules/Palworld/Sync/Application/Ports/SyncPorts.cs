using Tools.Api.Modules.Palworld.Sync.Application.Data;

namespace Tools.Api.Modules.Palworld.Sync.Application.Ports;

// Les fichiers de l'extracteur Palworld, un appel par fichier.
public interface IPalworldSyncDataProvider
{
    Task<List<ItemSyncData>> FetchItems();
    Task<List<ElementSyncData>> FetchElements();
    Task<List<WorkSuitabilitySyncData>> FetchWorkSuitabilities();
    Task<List<WorkPrioritySyncData>> FetchWorkPriorities();
    Task<List<SkillSyncData>> FetchSkills();

    // Null quand l'extracteur ne publie pas le fichier : le catalogue des talents est facultatif.
    Task<List<PassiveSkillSyncData>?> FetchDisplayablePassiveSkills();

    Task<List<PalSyncData>> FetchPals();
    Task<List<BreedingExceptionSyncData>> FetchBreedingExceptions();
    Task<List<MerchantSyncData>> FetchMerchants();
}

// Écritures de la synchronisation. Toutes exigent la transaction ouverte par le use case.
public interface IPalworldCatalogueSyncRepository
{
    Task<long> UpsertItem(ItemSyncData item);

    Task<List<ElementRef>> FindAllElements();
    Task<long> InsertElement(ElementSyncData element);
    Task UpdateElement(long id, ElementSyncData element);
    Task DeleteElement(long id);

    Task<List<WorkSuitabilityRef>> FindAllWorkSuitabilities();
    Task<long> InsertWorkSuitability(WorkSuitabilitySyncData workSuitability);
    Task UpdateWorkSuitability(long id, WorkSuitabilitySyncData workSuitability);
    Task DeleteWorkSuitability(long id);

    Task<List<WorkPriorityRef>> FindAllWorkPriorities();
    Task InsertWorkPriority(WorkPrioritySyncData workPriority, long? workSuitabilityId);
    Task UpdateWorkPriority(long id, WorkPrioritySyncData workPriority, long? workSuitabilityId);
    Task DeleteWorkPriority(long id);

    Task<List<SkillRef>> FindAllSkills();
    Task<long> InsertSkill(SkillSyncData skill, long? elementId);
    Task UpdateSkill(long id, SkillSyncData skill, long? elementId);
    Task DeleteSkill(long id);
    Task UpsertSkillSource(long skillId, SkillSyncData skill);

    Task<List<string>> FindAllPassiveSkillIds();
    Task UpsertPassiveSkill(PassiveSkillSyncData passiveSkill);
    Task DeletePassiveSkill(string id);

    Task<List<PalRef>> FindAllPals();
    Task<long> InsertPal(PalSyncData pal);
    Task UpdatePal(long id, PalSyncData pal);

    // Sans effet tant qu'un Pal du serveur appartient encore à l'espèce.
    Task DeletePal(long id);

    Task UpsertPalSource(long palId, PalSyncData pal);
    Task DeleteAllPalChildren();
    Task SavePalElements(long palId, PalSyncData pal, IReadOnlyDictionary<string, long> elementIdByPalElementType);
    Task SavePalWorkSuitabilities(long palId, PalSyncData pal, IReadOnlyDictionary<string, long> workSuitabilityIdBySlug);
    Task SavePalActiveSkills(long palId, PalSyncData pal, IReadOnlyDictionary<string, long> skillIdBySlug);
    Task SavePalPassiveSkills(long palId, PalSyncData pal);
    Task SavePalDrops(long palId, PalSyncData pal);

    Task DeleteAllBreedingExceptions();
    Task<bool> InsertBreedingException(long parentAPalId, string? parentAGender, long parentBPalId, string? parentBGender, long childPalId);

    Task<long> UpsertMerchant(MerchantSyncData merchant);
    Task DeleteMerchantOffers(long merchantId);
    Task<bool> InsertMerchantOffer(long merchantId, long itemId, MerchantOfferSyncData offer);
    Task<int> DeleteMerchantsNotIn(IReadOnlyCollection<string> externalIds);
}

using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Dofus.Breeds.Domain;
using Tools.Api.Modules.Dofus.Workshops.Application.Commands;
using Tools.Api.Modules.Dofus.Workshops.Application.Ports;
using Tools.Api.Modules.Dofus.Workshops.Application.Views;
using Tools.Api.Modules.Dofus.Workshops.Domain;

namespace Tools.Api.Modules.Dofus.Workshops.Application.Usecases;

// Copie dans mes ateliers celui d'un autre : ses objets à leur multiplicateur, repartis de zéro, avec mes choix.
public sealed class ImportWorkshopUseCase(
    UseCaseAuthorizer authorizer,
    IWorkshopRepository workshopRepository,
    IWorkshopItemRepository workshopItemRepository,
    IWorkshopTagRepository workshopTagRepository,
    IWorkshopReader workshopReader,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Dofus;

    // Tout atelier de la version est lisible, donc importable ; un refus n'importe rien.
    public async Task<WorkshopView> Execute(ImportWorkshopCommand command)
    {
        var userId = CurrentUser.UserId;
        if (!await workshopRepository.ExistsInVersion(command.SourceWorkshopId, command.GameVersionId))
            throw WorkshopErrors.WorkshopNotFound();

        var sourceItems = (await workshopRepository.FindItemQuantities(command.SourceWorkshopId))
            .DistinctBy(item => item.ItemId)
            .ToList();

        if (await workshopRepository.ExistsWithName(userId, command.GameVersionId, command.Name))
            throw WorkshopErrors.WorkshopNameTaken();
        var workshop = Workshop.Create(command.Name);

        var assetIdByBreedId = await workshopRepository.FindBreedAssetIds(command.GameVersionId, command.BreedIds);
        var sexByBreedId = assetIdByBreedId.ToDictionary(breed => breed.Key, breed => BreedSexes.DisplayedSexOf(breed.Value));

        // Seulement mes tags de cette version, jamais ceux du propriétaire.
        var myTagIds = (await workshopTagRepository.FindAll(userId, command.GameVersionId)).Select(tag => tag.Id).ToHashSet();
        var tagIds = command.TagIds.Where(myTagIds.Contains).ToList();

        var links = command.Links.Select((link, index) => ImportedLink(link, index)).ToList();

        long workshopId;
        await using (var transaction = await transactionManager.BeginAsync())
        {
            workshopId = await workshopRepository.Create(userId, command.GameVersionId, workshop);
            foreach (var item in sourceItems)
                await workshopItemRepository.AddItem(workshopId, item.ItemId, item.Quantity);
            await workshopRepository.AddBreeds(workshopId, command.GameVersionId, sexByBreedId);
            if (command.JobIds.Count > 0) await workshopRepository.AddJobs(workshopId, command.GameVersionId, command.JobIds);
            if (tagIds.Count > 0) await workshopRepository.AddTags(userId, workshopId, tagIds);
            foreach (var link in links)
                await workshopRepository.AddLink(workshopId, link.Source, link.Url, link.Label);
            await transaction.CommitAsync();
        }

        return await workshopReader.GetOwned(userId, workshopId);
    }

    // Même règles qu'à l'ajout puis à la modification d'un lien : un libellé choisi remplace celui déduit de l'URL.
    private static WorkshopLink ImportedLink(ImportWorkshopLink link, int index)
    {
        if (index >= WorkshopLinks.MaxPerWorkshop) throw WorkshopLinks.LimitReached();

        var source = WorkshopLinks.ParseSource(link.Source);
        var label = WorkshopLinks.ResolveLabel(source, link.Url);
        if (string.IsNullOrWhiteSpace(link.Label) || link.Label == label) return new WorkshopLink(0, source, link.Url!, label);

        var edited = WorkshopLinks.Edit(source, link.Url, link.Label);
        return new WorkshopLink(0, source, edited.Url, edited.Label);
    }
}

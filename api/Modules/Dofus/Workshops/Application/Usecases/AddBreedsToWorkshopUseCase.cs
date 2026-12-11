using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Dofus.Breeds.Domain;
using Tools.Api.Modules.Dofus.Workshops.Application.Ports;
using Tools.Api.Modules.Dofus.Workshops.Application.Views;

namespace Tools.Api.Modules.Dofus.Workshops.Application.Usecases;

// Les classes d'une autre version du jeu sont ignorées ; chacune prend la tête choisie pour l'atelier.
public sealed class AddBreedsToWorkshopUseCase(
    UseCaseAuthorizer authorizer,
    IWorkshopRepository workshopRepository,
    IWorkshopReader workshopReader,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Dofus;

    public async Task<WorkshopView> Execute(long workshopId, int gameVersionId, IReadOnlyCollection<long> breedIds)
    {
        var userId = CurrentUser.UserId;
        _ = await workshopRepository.FindOwned(userId, workshopId) ?? throw WorkshopErrors.WorkshopNotFound();

        var assetIdByBreedId = await workshopRepository.FindBreedAssetIds(gameVersionId, breedIds);
        var sexByBreedId = assetIdByBreedId.ToDictionary(breed => breed.Key, breed => BreedSexes.DisplayedSexOf(breed.Value));

        await using (var transaction = await transactionManager.BeginAsync())
        {
            await workshopRepository.AddBreeds(workshopId, gameVersionId, sexByBreedId);
            await transaction.CommitAsync();
        }

        return await workshopReader.GetOwned(userId, workshopId);
    }
}

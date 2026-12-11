using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Dofus.Workshops.Application.Ports;

namespace Tools.Api.Modules.Dofus.Workshops.Application.Usecases;

// Retirer une classe que l'atelier n'a pas ne fait rien.
public sealed class RemoveBreedFromWorkshopUseCase(
    UseCaseAuthorizer authorizer,
    IWorkshopRepository workshopRepository,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Dofus;

    public async Task Execute(long workshopId, long breedId)
    {
        _ = await workshopRepository.FindOwned(CurrentUser.UserId, workshopId) ?? throw WorkshopErrors.WorkshopNotFound();

        await using var transaction = await transactionManager.BeginAsync();
        await workshopRepository.RemoveBreed(workshopId, breedId);
        await transaction.CommitAsync();
    }
}

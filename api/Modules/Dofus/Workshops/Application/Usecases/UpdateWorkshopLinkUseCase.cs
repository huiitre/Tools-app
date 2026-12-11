using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Dofus.Workshops.Application.Ports;
using Tools.Api.Modules.Dofus.Workshops.Application.Views;
using Tools.Api.Modules.Dofus.Workshops.Domain;

namespace Tools.Api.Modules.Dofus.Workshops.Application.Usecases;

// La source d'un lien ne change pas.
public sealed class UpdateWorkshopLinkUseCase(
    UseCaseAuthorizer authorizer,
    IWorkshopRepository workshopRepository,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Dofus;

    public async Task<WorkshopLinkView> Execute(long workshopId, long linkId, string? url, string? label)
    {
        _ = await workshopRepository.FindOwned(CurrentUser.UserId, workshopId) ?? throw WorkshopErrors.WorkshopNotFound();
        var link = await workshopRepository.FindLink(workshopId, linkId) ?? throw WorkshopErrors.LinkNotFound();
        var edited = WorkshopLinks.Edit(link.Source, url, label);

        await using var transaction = await transactionManager.BeginAsync();
        await workshopRepository.UpdateLink(workshopId, linkId, edited.Url, edited.Label);
        await transaction.CommitAsync();

        return new WorkshopLinkView(linkId, link.Source.ToString(), edited.Url, edited.Label);
    }
}

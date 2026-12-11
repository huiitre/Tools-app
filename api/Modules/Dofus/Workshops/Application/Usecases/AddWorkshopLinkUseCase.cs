using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Dofus.Workshops.Application.Ports;
using Tools.Api.Modules.Dofus.Workshops.Application.Views;
using Tools.Api.Modules.Dofus.Workshops.Domain;

namespace Tools.Api.Modules.Dofus.Workshops.Application.Usecases;

public sealed class AddWorkshopLinkUseCase(
    UseCaseAuthorizer authorizer,
    IWorkshopRepository workshopRepository,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Dofus;

    public async Task<WorkshopLinkView> Execute(long workshopId, string? source, string? url)
    {
        _ = await workshopRepository.FindOwned(CurrentUser.UserId, workshopId) ?? throw WorkshopErrors.WorkshopNotFound();
        if (await workshopRepository.CountLinks(workshopId) >= WorkshopLinks.MaxPerWorkshop) throw WorkshopLinks.LimitReached();

        var linkSource = WorkshopLinks.ParseSource(source);
        var label = WorkshopLinks.ResolveLabel(linkSource, url);

        await using var transaction = await transactionManager.BeginAsync();
        var linkId = await workshopRepository.AddLink(workshopId, linkSource, url!, label);
        await transaction.CommitAsync();

        return new WorkshopLinkView(linkId, linkSource.ToString(), url!, label);
    }
}

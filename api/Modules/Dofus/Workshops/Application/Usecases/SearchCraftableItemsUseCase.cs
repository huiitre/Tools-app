using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Dofus.Game.Application.Ports;
using Tools.Api.Modules.Dofus.Items.Application.Views;
using Tools.Api.Modules.Dofus.Workshops.Application.Ports;

namespace Tools.Api.Modules.Dofus.Workshops.Application.Usecases;

// Objets craftables à ajouter à un atelier : ceux qu'il contient déjà sont exclus.
public sealed class SearchCraftableItemsUseCase(
    UseCaseAuthorizer authorizer,
    IGameRepository gameRepository,
    IWorkshopReader workshopReader
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Dofus;

    public async Task<List<ItemView>> Execute(int gameVersionId, long workshopId, string? query)
    {
        var gameVersion = await gameRepository.FindVersionById(gameVersionId) ?? throw WorkshopErrors.GameVersionNotFound();

        return await workshopReader.SearchCraftableItems(gameVersionId, gameVersion.Code, workshopId, query);
    }
}

using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Dofus.Catalogue.Application.Ports;
using Tools.Api.Modules.Dofus.Game.Application.Ports;
using Tools.Api.Modules.Dofus.Items.Application.Views;

namespace Tools.Api.Modules.Dofus.Catalogue.Application.Usecases;

public sealed class GetCatalogueRecipeUseCase(
    UseCaseAuthorizer authorizer,
    IGameRepository gameRepository,
    ICatalogueRepository catalogueRepository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.Dofus;

    // Le serveur ne sert qu'à choisir le format des images (Retro ou Dofus 3).
    public async Task<List<ItemView>> Execute(long itemId, int gameServerId)
    {
        var gameVersion = await gameRepository.FindVersionByServerId(gameServerId)
            ?? throw CatalogueErrors.GameServerNotFound();

        return await catalogueRepository.FindRecipeIngredients(itemId, gameVersion.Code);
    }
}

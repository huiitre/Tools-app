using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Outfitting.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Outfitting.Application.Services;
using Tools.Api.Modules.EliteDangerous.Outfitting.Domain;

namespace Tools.Api.Modules.EliteDangerous.Outfitting.Application.Usecases;

// Page de Spansh qui montre la même recherche, avec plus de stations et ses propres filtres.
public sealed class CreateSellerSearchPageUseCase(
    UseCaseAuthorizer authorizer,
    SoughtItemReader soughtItemReader,
    ISellerSearchPage sellerSearchPage,
    ILogger<CreateSellerSearchPageUseCase> logger
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task<SellerSearchPage> Execute(
        List<string> modules, string? ship, GalacticPosition from, bool fleetCarriers, CancellationToken cancellationToken)
    {
        var sought = await soughtItemReader.Read(modules, ship);
        try
        {
            return new SellerSearchPage(await sellerSearchPage.Create(sought, from, fleetCarriers, cancellationToken));
        }
        catch (GalaxySourceUnavailableException error)
        {
            logger.LogWarning("{Message}", error.Message);
            throw AppException.Unavailable("OUTFITTING_SELLERS_UNAVAILABLE", "Spansh ne répond pas pour le moment, réessaie dans un instant.");
        }
    }
}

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

// Stations où acheter des modules autour du commandant, avec ce que chacune vend.
public sealed class ListModuleSellersUseCase(
    UseCaseAuthorizer authorizer,
    IOutfittingCatalogue catalogue,
    ModuleSellerFinder moduleSellerFinder,
    ILogger<ListModuleSellersUseCase> logger
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task<ModuleSellers> Execute(List<string> symbols, GalacticPosition from, bool refresh, CancellationToken cancellationToken)
    {
        var reference = await catalogue.Read();
        var sought = symbols.Select(symbol => symbol.ToLowerInvariant()).Distinct()
            .Select(symbol => reference.Sought(symbol)
                ?? throw AppException.Validation("OUTFITTING_MODULE_NOT_SOLD", $"Module {symbol} inconnu, ou préconçu : il ne se cherche pas en station."))
            .ToList();

        try
        {
            return await moduleSellerFinder.Find(sought, from, refresh, cancellationToken);
        }
        catch (GalaxySourceUnavailableException error)
        {
            logger.LogWarning("{Message}", error.Message);
            throw AppException.Unavailable("OUTFITTING_SELLERS_UNAVAILABLE", "Spansh ne répond pas pour le moment, réessaie dans un instant.");
        }
    }
}

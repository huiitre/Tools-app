using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Engineering.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Tools.Api.Modules.EliteDangerous.Outfitting.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Outfitting.Application.Services;
using Tools.Api.Modules.EliteDangerous.Outfitting.Domain;

namespace Tools.Api.Modules.EliteDangerous.Outfitting.Application.Usecases;

// Vaisseau neuf, avec son équipement d'origine.
public sealed class GetStockShipUseCase(
    UseCaseAuthorizer authorizer,
    IOutfittingCatalogue catalogue,
    IEngineeringCatalogue engineeringCatalogue
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task<BuildSheet> Execute(string symbol)
    {
        var reference = await catalogue.Read();
        var ship = ShipModelFinder.Find(reference, symbol);
        return BuildSheet.Of(ship, [.. ship.Stock.Select(entry => new BuildModule(entry.Key, entry.Value, null))], reference,
            new BlueprintIndex(await engineeringCatalogue.FindShipBlueprints()));
    }
}

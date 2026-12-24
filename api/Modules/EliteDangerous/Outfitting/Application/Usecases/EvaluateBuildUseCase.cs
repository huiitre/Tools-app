using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Engineering.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Tools.Api.Modules.EliteDangerous.Outfitting.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Outfitting.Application.Services;
using Tools.Api.Modules.EliteDangerous.Outfitting.Domain;

namespace Tools.Api.Modules.EliteDangerous.Outfitting.Application.Usecases;

// Chiffre un équipement en cours de composition, sans rien enregistrer.
public sealed class EvaluateBuildUseCase(
    UseCaseAuthorizer authorizer,
    IOutfittingCatalogue catalogue,
    IEngineeringCatalogue engineeringCatalogue
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task<BuildSheet> Execute(string symbol, List<BuildModule> modules)
    {
        var reference = await catalogue.Read();
        return BuildSheet.Of(ShipModelFinder.Find(reference, symbol), modules, reference, new BlueprintIndex(await engineeringCatalogue.FindShipBlueprints()));
    }
}

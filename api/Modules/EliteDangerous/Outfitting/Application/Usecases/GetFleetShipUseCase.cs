using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Engineering.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Tools.Api.Modules.EliteDangerous.Outfitting.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Outfitting.Application.Services;
using Tools.Api.Modules.EliteDangerous.Outfitting.Domain;

namespace Tools.Api.Modules.EliteDangerous.Outfitting.Application.Usecases;

// Vaisseau du commandant tel que le journal l'a décrit, chiffré ; point de départ d'un projet.
public sealed class GetFleetShipUseCase(
    UseCaseAuthorizer authorizer,
    IOutfittingCatalogue catalogue,
    IEngineeringCatalogue engineeringCatalogue,
    ICommanderEngineeringRepository commanders
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task<BuildSheet> Execute(string commanderFid, int shipId)
    {
        var owned = (await commanders.FindAllByUserId(CurrentUser.UserId))
            .FirstOrDefault(state => state.CommanderFid == commanderFid)?.Ships.FirstOrDefault(ship => ship.ShipId == shipId);
        if (owned?.Modules is null)
        {
            throw AppException.NotFound("OUTFITTING_FLEET_SHIP_UNKNOWN", "Équipement inconnu : pilote ce vaisseau une fois avec Tools lancé.");
        }
        var reference = await catalogue.Read();
        var ship = ShipModelFinder.Find(reference, owned.Type);
        var blueprints = new BlueprintIndex(await engineeringCatalogue.FindShipBlueprints());
        return BuildSheet.Of(ship, ShipBuild.ModulesOf(ship, owned.Modules, blueprints), reference, blueprints);
    }
}

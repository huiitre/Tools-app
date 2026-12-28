using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.EliteDangerous.Commanders.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Engineering.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Tools.Api.Modules.EliteDangerous.Outfitting.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Outfitting.Domain;

namespace Tools.Api.Modules.EliteDangerous.Outfitting.Application.Services;

// Vaisseau du commandant tel que le journal l'a décrit, chiffré.
public sealed class FleetShipReader(
    IOutfittingCatalogue catalogue,
    IEngineeringCatalogue engineeringCatalogue,
    ICommanderStateRepository commanders)
{
    public async Task<BuildSheet> Read(long userId, string commanderFid, int shipId)
    {
        var owned = (await commanders.FindAllByUserId(userId))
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

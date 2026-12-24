using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Outfitting.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Outfitting.Application.Services;
using Tools.Api.Modules.EliteDangerous.Outfitting.Domain;

namespace Tools.Api.Modules.EliteDangerous.Outfitting.Application.Usecases;

// Modules qui entrent dans un emplacement, comme au chantier du jeu.
public sealed class ListSlotModulesUseCase(
    UseCaseAuthorizer authorizer,
    IOutfittingCatalogue catalogue
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task<List<FittedModule>> Execute(string symbol, string slotName)
    {
        var reference = await catalogue.Read();
        var ship = ShipModelFinder.Find(reference, symbol);
        var slot = ship.Slots.FirstOrDefault(candidate => candidate.Name == slotName)
            ?? throw AppException.NotFound("OUTFITTING_SLOT_UNKNOWN", $"Emplacement {slotName} inconnu sur ce vaisseau.");
        return [.. reference.Modules.Values.Where(module => SlotRules.Fits(ship, slot, module))
            .OrderBy(module => module.NameFr ?? module.Name, StringComparer.Ordinal).ThenByDescending(module => module.Class)
            .ThenBy(module => module.Rating, StringComparer.Ordinal).ThenBy(module => module.Key, StringComparer.Ordinal)
            .Select(module => FittedModule.Of(module, null))];
    }
}

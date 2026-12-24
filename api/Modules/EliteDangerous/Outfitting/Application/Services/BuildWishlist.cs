using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.EliteDangerous.Engineering.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Tools.Api.Modules.EliteDangerous.Outfitting.Domain;

namespace Tools.Api.Modules.EliteDangerous.Outfitting.Application.Services;

// Tient la wishlist à jour quand un projet est enregistré.
public sealed class BuildWishlist(IEngineeringCatalogue engineeringCatalogue, IEngineeringWishlistRepository wishlist)
{
    // previous : équipement avant l'enregistrement, vide pour un nouveau projet. Dans la transaction en cours.
    public async Task Update(long userId, ShipBuild build, IReadOnlyList<BuildModule> previous)
    {
        var (slots, lines) = build.WishlistChanges(previous);
        if (slots.Count == 0)
        {
            return;
        }
        var blueprints = new BlueprintIndex(await engineeringCatalogue.FindShipBlueprints());
        if (lines.Select(line => line.Problem(blueprints)).FirstOrDefault(problem => problem is not null) is { } problem)
        {
            throw AppException.Validation("ENGINEERING_WISHLIST_INVALID", problem);
        }
        await wishlist.ReplaceBuildLines(userId, build.Id, slots, lines);
    }
}

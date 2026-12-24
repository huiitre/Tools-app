using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.EliteDangerous.Outfitting.Domain;

namespace Tools.Api.Modules.EliteDangerous.Outfitting.Application.Services;

public static class ShipModelFinder
{
    public static ShipModel Find(OutfittingReference reference, string symbol) =>
        reference.Ships.GetValueOrDefault(symbol.ToLowerInvariant())
        ?? throw AppException.NotFound("OUTFITTING_SHIP_UNKNOWN", $"Aucune caractéristique connue pour le vaisseau {symbol}.");
}

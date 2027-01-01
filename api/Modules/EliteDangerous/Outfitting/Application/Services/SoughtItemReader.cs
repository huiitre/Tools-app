using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.EliteDangerous.Outfitting.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Outfitting.Domain;

namespace Tools.Api.Modules.EliteDangerous.Outfitting.Application.Services;

// Modules et vaisseau à chercher en station, d'après leurs symboles.
public sealed class SoughtItemReader(IOutfittingCatalogue catalogue)
{
    public async Task<List<SoughtItem>> Read(List<string> modules, string? ship)
    {
        if (modules.Count == 0 && ship is null) throw AppException.Validation("OUTFITTING_NOTHING_SOUGHT", "Aucun module ni vaisseau à chercher.");

        var reference = await catalogue.Read();
        var items = modules.Select(symbol => symbol.ToLowerInvariant()).Distinct()
            .Select(SoughtItem (symbol) => reference.Sought(symbol)
                ?? throw AppException.Validation("OUTFITTING_MODULE_NOT_SOLD", $"Module {symbol} inconnu, ou préconçu : il ne se cherche pas en station."))
            .ToList();
        if (ship is not null)
            items.Add(reference.SoughtShip(ship.ToLowerInvariant()) ?? throw AppException.Validation("OUTFITTING_SHIP_UNKNOWN", $"Vaisseau {ship} inconnu."));
        return items;
    }
}

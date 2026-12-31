using Tools.Api.Modules.EliteDangerous.Markets.Domain;
using Tools.Api.Modules.EliteDangerous.Powerplay.Domain;
using Tools.Api.Modules.EliteDangerous.SpanshImports.Domain;

namespace Tools.Api.Modules.EliteDangerous.SpanshImports.Infrastructure;

// Traduit un système de Spansh dans les termes du jeu, ceux des messages EDDN.
public static class SpanshSystemReader
{
    // Spansh donne le type en toutes lettres ; clé absente : type inconnu du journal.
    private static readonly Dictionary<string, string> JournalTypes = new()
    {
        ["Asteroid base"] = "AsteroidBase",
        ["Coriolis Starport"] = "Coriolis",
        ["Dodec Starport"] = "Dodec",
        ["Mega ship"] = "MegaShip",
        ["Ocellus Starport"] = "Ocellus",
        ["Orbis Starport"] = "Orbis",
        ["Outpost"] = "Outpost",
        ["Planetary Construction Depot"] = "PlanetaryConstructionDepot",
        ["Planetary Outpost"] = "CraterOutpost",
        ["Planetary Port"] = "CraterPort",
        ["Settlement"] = "OnFootSettlement",
        ["Space Construction Depot"] = "SpaceConstructionDepot",
    };

    public static PopulatedSystem Read(SpanshSystem system)
    {
        var withMarket = (system.Stations ?? [])
            .Concat((system.Bodies ?? []).SelectMany(body => body.Stations ?? []))
            .Where(station => station.Market?.Commodities is not null)
            .ToList();

        return new PopulatedSystem(
            ReadPowerplay(system),
            withMarket.Select(station => ReadStation(system, station)).ToList(),
            withMarket.Select(station => ReadMarket(system, station)).ToList());
    }

    private static SystemPowerplay? ReadPowerplay(SpanshSystem system) =>
        system is { PowerState: { } state, Timestamps.PowerState: { } observedAt }
            ? new SystemPowerplay(
                system.Id64,
                system.Name,
                system.Coords.X,
                system.Coords.Y,
                system.Coords.Z,
                observedAt.UtcDateTime,
                state,
                system.ControllingPower,
                system.Powers ?? [],
                system.PowerStateControlProgress,
                system.PowerStateReinforcement,
                system.PowerStateUndermining,
                (system.PowerConflictProgress ?? []).DistinctBy(rival => rival.Power).ToDictionary(rival => rival.Power, rival => rival.Progress))
            : null;

    private static Station ReadStation(SpanshSystem system, SpanshStation station) => new(
        station.Id,
        station.Name,
        system.Name,
        system.Id64,
        system.Coords.X,
        system.Coords.Y,
        system.Coords.Z,
        JournalTypes.GetValueOrDefault(station.Type ?? ""),
        station.DistanceToArrival,
        station.LandingPads?.Small,
        station.LandingPads?.Medium,
        station.LandingPads?.Large,
        HasMarket: true,
        station.UpdateTime.UtcDateTime);

    private static StationMarket ReadMarket(SpanshSystem system, SpanshStation station) => new(
        station.Id,
        station.Name,
        system.Name,
        (station.Market!.UpdateTime ?? station.UpdateTime).UtcDateTime,
        IsComplete: true,
        station.Market.Commodities!
            .Select(line => new MarketCommodity(line.Symbol.ToLowerInvariant(), line.BuyPrice, line.SellPrice, line.Supply, line.Demand))
            .DistinctBy(commodity => commodity.Symbol)
            .ToList());
}

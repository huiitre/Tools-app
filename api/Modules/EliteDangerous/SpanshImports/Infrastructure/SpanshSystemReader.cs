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

    // Le marché n'y est pas : il se déduit de la liste des marchandises.
    private static readonly Dictionary<string, StationService> Services = new()
    {
        ["Powerplay"] = StationService.PowerContact,
        ["Universal Cartographics"] = StationService.Cartographics,
        ["Vista Genomics"] = StationService.VistaGenomics,
        ["Search and Rescue"] = StationService.SearchRescue,
    };

    public static PopulatedSystem Read(SpanshSystem system)
    {
        var stations = (system.Stations ?? []).Select(station => (Station: station, Body: (string?)null))
            .Concat((system.Bodies ?? []).SelectMany(body => (body.Stations ?? []).Select(station => (Station: station, Body: (string?)body.Name))))
            .ToList();

        return new PopulatedSystem(
            ReadPowerplay(system),
            stations.Select(place => ReadStation(system, place.Station, place.Body)).Where(station => station.Services.Count > 0).ToList(),
            stations.Where(place => HasMarket(place.Station)).Select(place => ReadMarket(system, place.Station)).ToList());
    }

    private static bool HasMarket(SpanshStation station) => station.Market?.Commodities is not null;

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
                (system.PowerConflictProgress ?? []).DistinctBy(rival => rival.Power).ToDictionary(rival => rival.Power, rival => rival.Progress),
                system.Government is { } government ? government == "Anarchy" : null)
            : null;

    private static Station ReadStation(SpanshSystem system, SpanshStation station, string? bodyName) => new(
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
        ReadServices(station),
        bodyName,
        FactionAtWar: station.ControllingFactionState is "War" or "Civil War",
        station.UpdateTime.UtcDateTime);

    private static List<StationService> ReadServices(SpanshStation station)
    {
        var services = (station.Services ?? []).Where(Services.ContainsKey).Select(name => Services[name]).Distinct().ToList();
        if (HasMarket(station)) services.Add(StationService.Market);
        return services;
    }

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

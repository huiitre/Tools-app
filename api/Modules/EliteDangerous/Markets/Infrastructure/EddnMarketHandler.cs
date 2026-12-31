using System.Text.Json;
using System.Text.Json.Serialization;
using Tools.Api.Modules.EliteDangerous.Eddn.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Eddn.Domain;
using Tools.Api.Modules.EliteDangerous.Markets.Application.Services;
using Tools.Api.Modules.EliteDangerous.Markets.Domain;

namespace Tools.Api.Modules.EliteDangerous.Markets.Infrastructure;

// Marchés (messages « commodity ») et stations (amarrages), lus sur EDDN.
public sealed class EddnMarketHandler(MarketRecorder recorder) : IEddnMessageHandler
{
    private const string MarketType = "commodity";
    private const string DockingType = "journal/Docked";

    // Noms du journal du jeu.
    private static readonly Dictionary<string, StationService> Services = new(StringComparer.OrdinalIgnoreCase)
    {
        ["commodities"] = StationService.Market,
        ["powerplay"] = StationService.PowerContact,
        ["exploration"] = StationService.Cartographics,
        ["vistagenomics"] = StationService.VistaGenomics,
        ["searchrescue"] = StationService.SearchRescue,
    };

    public bool Handles(string messageType) => messageType is MarketType or DockingType;

    public async Task Handle(EddnMessage message)
    {
        if (message.Type == MarketType)
        {
            if (ReadMarket(message) is { } market) await recorder.RecordMarket(market, DateTime.UtcNow);
        }
        else if (ReadStation(message.Content) is { } station)
        {
            await recorder.RecordStation(station, DateTime.UtcNow);
        }
    }

    // Null : station non identifiée.
    public static StationMarket? ReadMarket(EddnMessage message)
    {
        var market = message.Content.Deserialize<Market>();
        if (market is not { MarketId: { } id, StationName: { } station, SystemName: { } system, Timestamp: { } timestamp, Commodities: { } lines })
        {
            return null;
        }

        return new StationMarket(
            id,
            station,
            system,
            timestamp.UtcDateTime,
            // Le fichier du jeu omet les articles de récupération (capsules de survie, otages…) ; le serveur de Frontier donne tout.
            IsComplete: message.IsFromCompanionApi,
            lines
                .Select(line => new MarketCommodity(line.Name.ToLowerInvariant(), line.BuyPrice, line.SellPrice, line.Stock, line.Demand))
                .DistinctBy(commodity => commodity.Symbol)
                .ToList());
    }

    // Null : station non identifiée.
    public static Station? ReadStation(JsonElement content)
    {
        var docking = content.Deserialize<Docking>();
        if (docking is not
            {
                MarketID: { } id, StationName: { } name, StarSystem: { } system, SystemAddress: { } address,
                StarPos: [var x, var y, var z], Timestamp: { } timestamp
            })
        {
            return null;
        }

        return new Station(
            id,
            name,
            system,
            address,
            x,
            y,
            z,
            docking.StationType,
            docking.DistFromStarLS,
            docking.LandingPads?.Small,
            docking.LandingPads?.Medium,
            docking.LandingPads?.Large,
            (docking.StationServices ?? []).Where(Services.ContainsKey).Select(name => Services[name]).Distinct().ToList(),
            BodyName: null,
            FactionAtWar: docking.StationFaction?.FactionState is "War" or "CivilWar",
            timestamp.UtcDateTime);
    }

    private sealed record Market(
        [property: JsonPropertyName("timestamp")] DateTimeOffset? Timestamp,
        [property: JsonPropertyName("marketId")] long? MarketId,
        [property: JsonPropertyName("stationName")] string? StationName,
        [property: JsonPropertyName("systemName")] string? SystemName,
        [property: JsonPropertyName("commodities")] Line[]? Commodities);

    private sealed record Line(
        [property: JsonPropertyName("name"), JsonRequired] string Name,
        [property: JsonPropertyName("buyPrice")] int BuyPrice,
        [property: JsonPropertyName("sellPrice")] int SellPrice,
        [property: JsonPropertyName("stock")] int Stock,
        [property: JsonPropertyName("demand")] int Demand);

    // Noms des champs du journal du jeu.
    private sealed record Docking(
        [property: JsonPropertyName("timestamp")] DateTimeOffset? Timestamp,
        long? MarketID,
        string? StationName,
        string? StationType,
        string? StarSystem,
        long? SystemAddress,
        double[]? StarPos,
        double? DistFromStarLS,
        Pads? LandingPads,
        string[]? StationServices,
        Faction? StationFaction);

    private sealed record Faction(string? FactionState);

    private sealed record Pads(int? Small, int? Medium, int? Large);
}

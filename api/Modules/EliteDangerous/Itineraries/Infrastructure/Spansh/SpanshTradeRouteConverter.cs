using System.Text.Json;
using System.Text.Json.Nodes;
using Tools.Api.Modules.EliteDangerous.Itineraries.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Itineraries.Domain;
using static Tools.Api.Modules.EliteDangerous.Itineraries.Infrastructure.Spansh.SpanshJson;

namespace Tools.Api.Modules.EliteDangerous.Itineraries.Infrastructure.Spansh;

// Spansh décrit des échanges (d'une station à la suivante) ; une étape de Tools est une station : ce qu'on y vend, puis
// ce qu'on y achète pour la suivante.
public static class SpanshTradeRouteConverter
{
    public static bool IsTradeRoute(JsonElement result) =>
        result.ValueKind == JsonValueKind.Array
        && result.GetArrayLength() > 0
        && TryGet(result[0], "commodities", out _);

    public static bool IsTradeLoops(JsonElement result) => HasList(result, "loops");

    public static List<ImportedRoute> Convert(JsonElement result) => [ConvertHops(result.EnumerateArray().ToList())];

    // Une boucle = un itinéraire : sa dernière étape ramène à la station de départ.
    public static List<ImportedRoute> ConvertLoops(JsonElement result) =>
        ReadList(result, "loops")
            .Select(loop => ReadList(loop, "hops"))
            .Where(hops => hops.Count > 0)
            .Select(ConvertHops)
            .ToList();

    private static ImportedRoute ConvertHops(List<JsonElement> hops)
    {
        var steps = new JsonArray();

        for (var index = 0; index <= hops.Count; index++)
        {
            var arrival = index > 0 ? hops[index - 1] : default;
            var departure = index < hops.Count ? hops[index] : default;
            steps.Add(StationStep(arrival, departure));
        }

        return new ImportedRoute(
            ItineraryType.Trade,
            Route(ItineraryType.Trade, EndpointParameters(steps), steps));
    }

    private static JsonObject StationStep(JsonElement arrival, JsonElement departure)
    {
        if (!TryGet(departure, "source", out var station)) TryGet(arrival, "destination", out station);

        // Nombre de sauts non donné par Spansh : seule la distance est connue.
        var step = Step(ReadLong(station, "system_id64"), ReadString(station, "system"), 0, ReadDouble(arrival, "distance"));

        step["trade"] = new JsonObject
        {
            ["station"] = ReadString(station, "station"),
            ["distance_to_arrival"] = ReadDouble(station, "distance_to_arrival"),
            ["prices_updated_at"] = ReadLong(station, "market_updated_at"),
            ["sell"] = Goods(arrival, "destination_commodity", "sell_price"),
            ["buy"] = Goods(departure, "source_commodity", "buy_price"),
            ["profit"] = Commodities(arrival).Sum(Profit),
        };

        return step;
    }

    // Une route commerciale liste plusieurs marchandises par échange, une boucle n'en a qu'une, sans quantité.
    private static List<JsonElement> Commodities(JsonElement hop) =>
        TryGet(hop, "commodity", out var commodity) ? [commodity] : ReadList(hop, "commodities");

    private static JsonArray Goods(JsonElement hop, string market, string price)
    {
        var goods = new JsonArray();
        foreach (var commodity in Commodities(hop))
        {
            TryGet(commodity, market, out var offer);
            goods.Add(new JsonObject
            {
                ["name"] = ReadString(commodity, "name"),
                ["amount"] = ReadLong(commodity, "amount"),
                ["price"] = ReadLong(offer, price),
            });
        }

        return goods;
    }

    // Sans quantité (boucle), le profit est celui d'une tonne.
    private static long Profit(JsonElement commodity) =>
        TryGet(commodity, "total_profit", out _) ? ReadLong(commodity, "total_profit") : ReadLong(commodity, "profit");
}

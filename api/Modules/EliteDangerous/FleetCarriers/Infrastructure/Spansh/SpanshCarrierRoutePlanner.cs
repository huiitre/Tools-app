using System.Globalization;
using System.Text.Json;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Ports;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Domain;
using Tools.Api.Modules.EliteDangerous.Galaxy.Infrastructure;
using Tools.Api.Modules.EliteDangerous.Itineraries.Infrastructure.Spansh;

namespace Tools.Api.Modules.EliteDangerous.FleetCarriers.Infrastructure.Spansh;

// « Fleet Carrier Router » de Spansh : `POST /api/fleetcarrier/route`, même résultat que son export JSON.
public sealed class SpanshCarrierRoutePlanner(HttpClient httpClient) : ICarrierRoutePlanner
{
    public async Task<PlannedCarrierRoute?> Plan(CarrierRoutePlan plan, CancellationToken cancellationToken)
    {
        using var finished = await SpanshJob.Run(httpClient, "api/fleetcarrier/route", ToForm(plan), "jumps", cancellationToken);
        return finished is null ? null : ToRoute(finished.RootElement.GetProperty("result"));
    }

    public static PlannedCarrierRoute ToRoute(JsonElement result) => new(
        SpanshCarrierRouteReader.ReadSteps(result),
        (int)Math.Round(SpanshJson.ReadList(result, "jumps").Sum(jump => SpanshJson.ReadDouble(jump, "fuel_used"))));

    private static List<KeyValuePair<string, string>> ToForm(CarrierRoutePlan plan)
    {
        var capacity = Text(TritiumConsumption.MaxCapacity);
        return
        [
            new("source", plan.Source),
            .. plan.Destinations.Select(name => new KeyValuePair<string, string>("destinations", name)),
            new("capacity", capacity),
            new("mass", capacity),
            new("capacity_used", Text(plan.UsedSpace)),
            new("fuel_loaded", Text(plan.Tank)),
            new("tritium_stored", Text(plan.HoldTritium)),
            new("calculate_starting_fuel", "0"),
        ];
    }

    private static string Text(int value) => value.ToString(CultureInfo.InvariantCulture);
}

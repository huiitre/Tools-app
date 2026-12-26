using System.Globalization;
using System.Text.Json;
using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Galaxy.Infrastructure;
using Tools.Api.Modules.EliteDangerous.Itineraries.Infrastructure.Spansh;
using Tools.Api.Modules.EliteDangerous.Searches.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Searches.Domain;
using static Tools.Api.Modules.EliteDangerous.Itineraries.Infrastructure.Spansh.SpanshJson;

namespace Tools.Api.Modules.EliteDangerous.Searches.Infrastructure;

// « Exact plotter » de Spansh : `POST /api/generic/route`. Le vaisseau part réservoir plein.
public sealed class SpanshTravelRoutePlanner(HttpClient httpClient) : ITravelRoutePlanner
{
    public async Task<Guid?> Start(TravelPlan plan, CancellationToken cancellationToken) =>
        await SpanshJob.Submit(httpClient, "api/generic/route", ToForm(plan), cancellationToken);

    public async Task<TravelProgress> Read(Guid jobId, CancellationToken cancellationToken)
    {
        using var document = await SpanshJob.Read(httpClient, jobId, cancellationToken);
        return ToProgress(document.RootElement);
    }

    public static TravelProgress ToProgress(JsonElement root)
    {
        // Sans numéro de calcul, l'erreur est une panne de Spansh, pas une réponse à ce trajet.
        var error = ReadString(root, "error");
        if (error.Length > 0)
            return ReadString(root, "job").Length > 0 ? new TravelProgress(true, null) : throw new GalaxySourceUnavailableException("spansh", error);

        var hasResult = TryGet(root, "result", out var result) && result.ValueKind == JsonValueKind.Object;
        if (!hasResult) return new TravelProgress(ReadString(root, "state") == "completed", null);

        var jumps = ReadList(result, "jumps");
        if (jumps.Count < 2) return new TravelProgress(true, null);

        // Sans neutrons demandés, une étoile à neutrons croisée n'est pas à utiliser.
        var supercharge = TryGet(root, "parameters", out var parameters) && ReadBool(parameters, "use_supercharge");
        // À l'arrivée, il n'y a plus rien à faire.
        var stops = jumps[..^1];
        return new TravelProgress(true, new PlannedTravel(
            ReadString(jumps[0], "name"),
            ReadString(jumps[^1], "name"),
            jumps.Count - 1,
            supercharge ? stops.Count(jump => ReadBool(jump, "has_neutron")) : 0,
            stops.Count(jump => ReadBool(jump, "must_refuel")),
            jumps.Sum(jump => ReadDouble(jump, "distance")),
            SpanshTravelRouteConverter.ConvertJumps(result, supercharge).RouteData));
    }

    public static List<KeyValuePair<string, string>> ToForm(TravelPlan plan)
    {
        List<KeyValuePair<string, string>> form =
        [
            new("source", plan.Source),
            new("destination", plan.Destination),
            new("use_supercharge", Flag(plan.UseNeutrons)),
            new("refuel_every_scoopable", Flag(plan.RefuelEverywhere)),
            new("is_supercharged", "0"),
            new("use_injections", "0"),
            new("use_injections_when_required", "0"),
            new("exclude_secondary", "0"),
            new("fuel_power", Text(plan.Drive.FuelPower)),
            new("fuel_multiplier", Text(plan.Drive.FuelMultiplier)),
            new("optimal_mass", Text(plan.Drive.OptimalMass)),
            new("max_fuel_per_jump", Text(plan.Drive.MaxFuel)),
            new("supercharge_multiplier", Text(plan.Drive.SuperchargeMultiplier)),
            new("injection_multiplier", "2"),
            new("base_mass", Text(plan.Mass.Unladen + plan.Mass.ReserveFuel)),
            new("tank_size", Text(plan.Mass.Fuel)),
            new("internal_tank_size", Text(plan.Mass.ReserveFuel)),
            new("reserve_size", "0"),
            new("cargo", Text(plan.Cargo)),
            new("max_time", "60"),
            new("algorithm", "optimistic"),
        ];
        if (plan.Drive.RangeBonus > 0) form.Add(new("range_boost", Text(plan.Drive.RangeBonus)));
        return form;
    }

    private static string Flag(bool value) => value ? "1" : "0";

    private static string Text(double value) => value.ToString(CultureInfo.InvariantCulture);
}

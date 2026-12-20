using System.Globalization;
using System.Text.Json;
using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Views;

namespace Tools.Api.Modules.EliteDangerous.Galaxy.Infrastructure;

// Astre au format d'EDSM, que Spansh reprend : ramené aux unités et libellés du journal (conversions d'Elite Nexus).
public static class EdsmStyleBodyReader
{
    private const double StandardG = 9.80665;
    private const double StandardAtmPa = 101_325.0;

    // Système au format d'EDSM : nom et liste d'astres.
    public static KnownSystemView ReadSystem(JsonElement system, long id64, string source)
    {
        var name = system.TryGetProperty("name", out var n) && n.ValueKind == JsonValueKind.String ? n.GetString()! : "";
        var bodies = new List<KnownBodyView>();
        if (system.TryGetProperty("bodies", out var list) && list.ValueKind == JsonValueKind.Array)
        {
            foreach (var body in list.EnumerateArray())
            {
                if (Read(body) is { } known) bodies.Add(known);
            }
        }
        return new KnownSystemView(id64, name, source, bodies);
    }

    // Null pour ce qui n'est ni une étoile ni une planète, ou sans numéro d'astre.
    public static KnownBodyView? Read(JsonElement body)
    {
        var kind = Text(body, "type");
        var subType = Text(body, "subType");
        if (subType is null || !body.TryGetProperty("bodyId", out var id) || id.ValueKind != JsonValueKind.Number) return null;

        string? type = kind switch
        {
            "Star" => JournalStarType(subType),
            "Planet" => JournalPlanetClass(subType),
            _ => null,
        };
        if (type is null) return null;

        var signals = Object(body, "signals");
        var terraforming = Text(body, "terraformingState");
        return new KnownBodyView(
            id.GetInt32(),
            Text(body, "name") ?? "",
            kind == "Star" ? "star" : "planet",
            type,
            Number(body, "distanceToArrival"),
            Bool(body, "isLandable"),
            terraforming is not null && !terraforming.Equals("Not terraformable", StringComparison.OrdinalIgnoreCase),
            Parents(body),
            Text(body, "luminosity"),
            Atmosphere(Text(body, "atmosphereType")),
            Shares(body, "atmosphereComposition", JournalGasName),
            Number(body, "gravity") * StandardG,
            Number(body, "surfaceTemperature"),
            Number(body, "surfacePressure") * StandardAtmPa,
            Volcanism(Text(body, "volcanismType")),
            Shares(body, "materials", name => name.ToLowerInvariant()),
            Number(body, "orbitalPeriod") * 86_400,
            Number(body, "earthMasses"),
            Number(body, "solarMasses"),
            SignalCount(signals, "$SAA_SignalType_Biological;"),
            SignalCount(signals, "$SAA_SignalType_Geological;"),
            Genera(signals),
            Latest(Date(Text(body, "updateTime")), signals is { } s ? Date(Text(s, "updateTime")) : null));
    }

    // Sous-type d'EDSM → PlanetClass du journal.
    public static string JournalPlanetClass(string subType)
    {
        var s = subType.Trim();
        return s switch
        {
            "Metal-rich body" => "Metal rich body",
            "High metal content world" => "High metal content body",
            "Rocky Ice world" or "Rocky ice world" => "Rocky ice body",
            "Earth-like world" => "Earthlike body",
            "Gas giant with water-based life" => "Gas giant with water based life",
            "Gas giant with ammonia-based life" => "Gas giant with ammonia based life",
            "Helium-rich gas giant" => "Helium rich gas giant",
            _ when s.StartsWith("Class ") && s.EndsWith(" gas giant") => $"Sudarsky class {s[6..^10]} gas giant",
            _ => s,
        };
    }

    // Sous-type d'EDSM (« K (Yellow-Orange) Star », « White Dwarf (DA) Star ») → StarType du journal ; null si inconnu.
    public static string? JournalStarType(string subType)
    {
        var s = subType.Trim();
        var l = s.ToLowerInvariant();
        var fixedType = l switch
        {
            "t tauri star" => "TTS",
            "herbig ae/be star" => "AeBe",
            "neutron star" => "N",
            "black hole" => "H",
            "supermassive black hole" => "SupermassiveBlackHole",
            "c star" => "C",
            "cn star" => "CN",
            "cj star" => "CJ",
            "ms-type star" => "MS",
            "s-type star" => "S",
            _ => null,
        };
        if (fixedType is not null) return fixedType;
        if (l.StartsWith("white dwarf"))
        {
            var parts = s.Split('(', ')');
            return parts.Length > 1 ? parts[1].Trim() : "D";
        }
        if (s.StartsWith("Wolf-Rayet")) return "W" + s["Wolf-Rayet".Length..].Trim().Replace("Star", "").Trim();

        var spectral = s.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        if (spectral is not ("O" or "B" or "A" or "F" or "G" or "K" or "M" or "L" or "T" or "Y")) return null;
        return spectral switch
        {
            "A" or "B" when l.Contains("super giant") => $"{spectral}_BlueWhiteSuperGiant",
            "F" or "G" when l.Contains("super giant") => $"{spectral}_WhiteSuperGiant",
            "M" when l.Contains("super giant") => "M_RedSuperGiant",
            "M" when l.Contains("giant") => "M_RedGiant",
            "K" when l.Contains("giant") => "K_OrangeGiant",
            _ => spectral,
        };
    }

    // « Carbon dioxide » → « CarbonDioxide », comme le journal.
    private static string JournalGasName(string name) =>
        string.Concat(name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(word => char.ToUpperInvariant(word[0]) + word[1..]));

    // « Thin Carbon dioxide » : texte que la prédiction sait lire ; « No atmosphere » : pas d'air.
    private static string? Atmosphere(string? type) =>
        type is null || type.Equals("No atmosphere", StringComparison.OrdinalIgnoreCase) ? null : type;

    // « Major Rocky Magma » → « major rocky magma volcanism », comme le journal.
    private static string? Volcanism(string? type)
    {
        var v = type?.Trim();
        if (string.IsNullOrEmpty(v) || v.Equals("No volcanism", StringComparison.OrdinalIgnoreCase)) return null;
        return $"{v.ToLowerInvariant()} volcanism";
    }

    private static List<KnownParentView> Parents(JsonElement body)
    {
        var parents = new List<KnownParentView>();
        if (!body.TryGetProperty("parents", out var list) || list.ValueKind != JsonValueKind.Array) return parents;
        foreach (var parent in list.EnumerateArray())
        {
            foreach (var entry in parent.EnumerateObject())
            {
                if (entry.Value.ValueKind != JsonValueKind.Number) continue;
                var kind = entry.Name switch { "Star" => "star", "Planet" => "planet", "Ring" => "ring", _ => "barycentre" };
                parents.Add(new KnownParentView(kind, entry.Value.GetInt32()));
            }
        }
        return parents;
    }

    private static List<KnownShareView> Shares(JsonElement body, string property, Func<string, string> name)
    {
        var shares = new List<KnownShareView>();
        if (Object(body, property) is not { } map) return shares;
        foreach (var entry in map.EnumerateObject())
        {
            if (entry.Value.ValueKind == JsonValueKind.Number) shares.Add(new KnownShareView(name(entry.Name), entry.Value.GetDouble()));
        }
        return shares;
    }

    private static int SignalCount(JsonElement? signals, string key)
    {
        if (signals is not { } s || Object(s, "signals") is not { } counts) return 0;
        return counts.TryGetProperty(key, out var count) && count.ValueKind == JsonValueKind.Number ? count.GetInt32() : 0;
    }

    private static List<string> Genera(JsonElement? signals)
    {
        if (signals is not { } s || !s.TryGetProperty("genuses", out var list) || list.ValueKind != JsonValueKind.Array) return [];
        return list.EnumerateArray().Where(g => g.ValueKind == JsonValueKind.String).Select(g => g.GetString()!).ToList();
    }

    private static DateTime? Latest(DateTime? a, DateTime? b) => a is null ? b : b is null ? a : (a > b ? a : b);

    // Spansh : « 2020-02-16T17:19:33Z » ; EDSM : « 2026-12-20 14:49:17 », en UTC.
    private static DateTime? Date(string? text) =>
        DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var date)
            ? date
            : null;

    private static JsonElement? Object(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.Object ? value : null;

    private static string? Text(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static double? Number(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : null;

    private static bool Bool(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.True;
}

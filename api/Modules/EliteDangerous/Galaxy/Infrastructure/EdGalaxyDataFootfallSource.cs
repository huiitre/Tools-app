using System.Globalization;
using System.Text.Json;
using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Views;

namespace Tools.Api.Modules.EliteDangerous.Galaxy.Infrastructure;

// EDGalaxyData : messages EDDN archivés, astre par astre (règles d'Elite Nexus). Le plus récent qui tranche gagne :
// un ScanOrganic (quelqu'un a prélevé au sol), sinon un Scan qui porte encore WasFootfalled.
public sealed class EdGalaxyDataFootfallSource(HttpClient httpClient) : IFootfallSource
{
    public const string BaseUrl = "https://edgalaxydata.space/";
    private const string Source = "edgalaxydata";
    private const string LookupPath = "eddn-lookup-v2/";
    // WasFootfalled n'existe dans les scans EDDN que depuis le jeu 4.2.1, le 29/09/2025.
    private const string FootfallKeySince = "2025-09-29T00:00:00Z";
    private const int ExtractsPerBody = 2;
    // Outils d'envoi qui retirent WasFootfalled des scans.
    private static readonly string[] StripsFootfall = ["eddiscovery", "eddlite", "materials helper", "edomh"];
    // Service bénévole : une requête à la fois, tous appelants confondus.
    private static readonly SemaphoreSlim OneAtATime = new(1, 1);

    public async Task<BodyFootfallView> FindFootfall(long systemId64, int bodyId, CancellationToken cancellationToken)
    {
        var unknown = new BodyFootfallView(bodyId, null, null);
        var matches = new List<(DateTime At, JsonElement Match)>();
        using var list = await Get($"{LookupPath}bodies/{systemId64}/{bodyId}?minDate={FootfallKeySince}&limitMatches=5", cancellationToken);
        if (list is null || list.RootElement.ValueKind != JsonValueKind.Array) return unknown;

        foreach (var entry in list.RootElement.EnumerateArray())
        {
            if (!entry.TryGetProperty("Matches", out var found) || found.ValueKind != JsonValueKind.Array) continue;
            foreach (var match in found.EnumerateArray())
            {
                if (Date(Text(match, "Timestamp")) is { } at) matches.Add((at, match.Clone()));
            }
        }

        var fetched = 0;
        foreach (var (at, match) in matches.OrderByDescending(m => m.At))
        {
            var eventType = Text(match, "EventType") ?? "";
            if (eventType.Equals("ScanOrganic", StringComparison.OrdinalIgnoreCase)) return new BodyFootfallView(bodyId, true, at);

            var software = (Text(match, "SoftwareName") ?? "").ToLowerInvariant();
            if (!eventType.Equals("Scan", StringComparison.OrdinalIgnoreCase)
                || StripsFootfall.Any(software.Contains)
                || !CarriesFootfall(Text(match, "GameVersion") ?? "")) continue;

            // Ne suivre que les extraits du même service, quoi qu'annonce la réponse.
            var extract = Text(match, "Extract") ?? "";
            var path = extract.IndexOf(LookupPath + "events/", StringComparison.Ordinal);
            if (!extract.Contains("://edgalaxydata.space/") || path < 0) continue;
            if (fetched == ExtractsPerBody) break;
            fetched++;

            using var envelope = await Get(extract[path..], cancellationToken);
            if (envelope is null || !envelope.RootElement.TryGetProperty("message", out var message)) continue;
            if (Number(message, "SystemAddress") != systemId64 || Number(message, "BodyID") != bodyId) continue;
            if (message.TryGetProperty("WasFootfalled", out var flag) && flag.ValueKind is JsonValueKind.True or JsonValueKind.False)
                return new BodyFootfallView(bodyId, flag.GetBoolean(), at);
        }
        return unknown;
    }

    // Version du jeu qui écrit WasFootfalled (4.2.1 ou plus) ; une version illisible a sa chance.
    public static bool CarriesFootfall(string gameVersion)
    {
        var parts = new List<int>();
        foreach (var part in gameVersion.Split('.').Take(3))
        {
            if (!int.TryParse(part.Trim(), out var number)) break;
            parts.Add(number);
        }
        if (parts.Count < 2) return true;
        int[] minimum = [4, 2, 1];
        for (var i = 0; i < parts.Count; i++)
        {
            if (parts[i] != minimum[i]) return parts[i] > minimum[i];
        }
        return parts.Count >= 3;
    }

    private async Task<JsonDocument?> Get(string path, CancellationToken cancellationToken)
    {
        await OneAtATime.WaitAsync(cancellationToken);
        try
        {
            return await GalaxyHttp.GetJson(httpClient, path, Source, cancellationToken);
        }
        finally
        {
            OneAtATime.Release();
        }
    }

    private static string? Text(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static long? Number(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetInt64() : null;

    private static DateTime? Date(string? text) =>
        DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var date)
            ? date
            : null;
}

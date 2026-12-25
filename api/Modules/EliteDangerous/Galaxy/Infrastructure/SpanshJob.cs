using System.Diagnostics;
using System.Text.Json;
using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Ports;
using static Tools.Api.Modules.EliteDangerous.Itineraries.Infrastructure.Spansh.SpanshJson;

namespace Tools.Api.Modules.EliteDangerous.Galaxy.Infrastructure;

// Calcul de route de Spansh : l'envoi rend un numéro de tâche, puis `GET /api/results/{job}` jusqu'au résultat.
internal static class SpanshJob
{
    private const string Name = "spansh";
    private static readonly TimeSpan FirstWait = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(8);
    // Avec l'envoi et le dernier appel, reste sous la minute qu'un serveur web laisse d'ordinaire à une requête.
    private static readonly TimeSpan Budget = TimeSpan.FromSeconds(30);

    // Document dont `result` contient la liste attendue ; null si Spansh ne connaît pas un des systèmes.
    public static async Task<JsonDocument?> Run(
        HttpClient httpClient, string url, List<KeyValuePair<string, string>> form, string expectedList, CancellationToken cancellationToken)
    {
        using var content = new FormUrlEncodedContent(form);
        using var submitted = await GalaxyHttp.PostJson(httpClient, url, content, Name, cancellationToken);
        if (submitted is null) return null;

        var job = ReadString(submitted.RootElement, "job");
        if (job.Length == 0) throw new GalaxySourceUnavailableException(Name, "calcul d'itinéraire sans identifiant");

        var started = Stopwatch.StartNew();
        var wait = FirstWait;
        while (started.Elapsed < Budget)
        {
            await Task.Delay(wait, cancellationToken);
            wait = wait * 2 < LongestWait ? wait * 2 : LongestWait;

            var document = await GalaxyHttp.GetJson(httpClient, $"api/results/{Uri.EscapeDataString(job)}", Name, cancellationToken)
                ?? throw new GalaxySourceUnavailableException(Name, "calcul d'itinéraire introuvable");
            if (TryGet(document.RootElement, "result", out var result) && HasList(result, expectedList)) return document;
            document.Dispose();
        }
        throw new GalaxySourceUnavailableException(Name, "calcul d'itinéraire trop long");
    }
}

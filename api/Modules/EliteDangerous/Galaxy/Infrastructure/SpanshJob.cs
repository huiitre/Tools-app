using System.Diagnostics;
using System.Net;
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
        if (await Submit(httpClient, url, form, cancellationToken) is not { } job) return null;

        var started = Stopwatch.StartNew();
        var wait = FirstWait;
        while (started.Elapsed < Budget)
        {
            await Task.Delay(wait, cancellationToken);
            wait = wait * 2 < LongestWait ? wait * 2 : LongestWait;

            var document = await Read(httpClient, job, cancellationToken);
            if (TryGet(document.RootElement, "result", out var result) && HasList(result, expectedList)) return document;
            var error = ReadString(document.RootElement, "error");
            document.Dispose();
            if (error.Length > 0) throw new GalaxySourceUnavailableException(Name, error);
        }
        throw new GalaxySourceUnavailableException(Name, "calcul d'itinéraire trop long");
    }

    // Lance un calcul sans l'attendre ; null si Spansh ne connaît pas un des systèmes.
    public static async Task<Guid?> Submit(HttpClient httpClient, string url, List<KeyValuePair<string, string>> form, CancellationToken cancellationToken)
    {
        using var content = new FormUrlEncodedContent(form);
        using var submitted = await GalaxyHttp.PostJson(httpClient, url, content, Name, cancellationToken);
        if (submitted is null) return null;

        return Guid.TryParse(ReadString(submitted.RootElement, "job"), out var job)
            ? job
            : throw new GalaxySourceUnavailableException(Name, "calcul d'itinéraire sans identifiant");
    }

    // État d'un calcul, avec son résultat s'il est terminé. Une route impossible revient en 500, avec `error` et le numéro du calcul.
    public static async Task<JsonDocument> Read(HttpClient httpClient, Guid job, CancellationToken cancellationToken) =>
        await GalaxyHttp.GetJson(httpClient, $"api/results/{job.ToString().ToUpperInvariant()}", Name, cancellationToken, HttpStatusCode.InternalServerError)
        ?? throw new GalaxySourceUnavailableException(Name, "calcul d'itinéraire introuvable");
}

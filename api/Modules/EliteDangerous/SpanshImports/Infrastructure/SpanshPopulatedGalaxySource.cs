using System.IO.Compression;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Tools.Api.Modules.EliteDangerous.SpanshImports.Application.Ports;
using Tools.Api.Modules.EliteDangerous.SpanshImports.Domain;

namespace Tools.Api.Modules.EliteDangerous.SpanshImports.Infrastructure;

// Export quotidien de Spansh : un tableau JSON compressé d'environ 5 Go (32 Go décompressé), un système par élément.
public sealed class SpanshPopulatedGalaxySource(HttpClient httpClient) : IPopulatedGalaxySource
{
    public const string BaseUrl = "https://downloads.spansh.co.uk/";

    public async Task<IPopulatedGalaxy> Open(CancellationToken cancellationToken)
    {
        var response = await httpClient.GetAsync("galaxy_populated.json.gz", HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        try
        {
            response.EnsureSuccessStatusCode();
            var length = response.Content.Headers.ContentLength ?? throw new InvalidDataException("Spansh ne donne pas la taille du fichier.");
            return new Galaxy(response, new CountingStream(await response.Content.ReadAsStreamAsync(cancellationToken)), length);
        }
        catch
        {
            response.Dispose();
            throw;
        }
    }

    private sealed class Galaxy(HttpResponseMessage response, CountingStream file, long length) : IPopulatedGalaxy
    {
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

        public double Progress => (double)file.BytesRead / length;

        public async IAsyncEnumerable<PopulatedSystem> ReadSystems([EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await using var json = new GZipStream(file, CompressionMode.Decompress);
            await foreach (var system in JsonSerializer.DeserializeAsyncEnumerable<SpanshSystem>(json, Json, cancellationToken))
            {
                if (system is not null) yield return SpanshSystemReader.Read(system);
            }
        }

        public async ValueTask DisposeAsync()
        {
            await file.DisposeAsync();
            response.Dispose();
        }
    }
}

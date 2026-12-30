using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Serialization;
using Tools.Api.Modules.EliteDangerous.Eddn.Domain;

namespace Tools.Api.Modules.EliteDangerous.Eddn.Infrastructure;

// Message EDDN brut : du JSON compressé en zlib.
public static class EddnMessageReader
{
    // Environ 60 fois le plus gros message observé : au-delà, le message est piégé ou cassé.
    public const int MaxJsonBytes = 4 * 1024 * 1024;

    private const string SchemaRoot = "/schemas/";
    private const string JournalSchema = "journal";

    // Null : message illisible.
    public static EddnMessage? Read(byte[] compressed)
    {
        try
        {
            var json = Decompress(compressed);
            if (json is null) return null;

            var envelope = JsonSerializer.Deserialize<Envelope>(json);
            // « https://eddn.edcd.io/schemas/journal/1 », suivi de « /test » pour un message d'essai.
            var schemaRef = envelope?.SchemaRef ?? "";
            var root = schemaRef.IndexOf(SchemaRoot, StringComparison.Ordinal);
            if (root < 0 || envelope!.Message.ValueKind != JsonValueKind.Object) return null;

            var schema = schemaRef[(root + SchemaRoot.Length)..].Split('/')[0];
            return new EddnMessage(
                schema,
                schema == JournalSchema ? ReadEvent(envelope!.Message) : null,
                envelope!.Header?.GameVersion,
                schemaRef.EndsWith("/test", StringComparison.Ordinal),
                envelope.Message);
        }
        catch (Exception exception) when (exception is InvalidDataException or JsonException)
        {
            return null;
        }
    }

    private static string? ReadEvent(JsonElement message) =>
        message.TryGetProperty("event", out var name) && name.ValueKind == JsonValueKind.String ? name.GetString() : null;

    // Null : contenu décompressé trop gros ; la lecture s'arrête à la limite, sans remplir la mémoire.
    private static byte[]? Decompress(byte[] compressed)
    {
        using var zlib = new ZLibStream(new MemoryStream(compressed), CompressionMode.Decompress);
        using var json = new MemoryStream();
        var buffer = new byte[16 * 1024];
        int read;
        while ((read = zlib.Read(buffer)) > 0)
        {
            if (json.Length + read > MaxJsonBytes) return null;
            json.Write(buffer, 0, read);
        }

        return json.ToArray();
    }

    private sealed record Envelope(
        [property: JsonPropertyName("$schemaRef")] string? SchemaRef,
        [property: JsonPropertyName("header")] Header? Header,
        [property: JsonPropertyName("message")] JsonElement Message);

    private sealed record Header([property: JsonPropertyName("gameversion")] string? GameVersion);
}

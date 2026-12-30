using System.Text.Json;

namespace Tools.Api.Modules.EliteDangerous.Eddn.Domain;

// Un message partagé par un joueur sur EDDN. Event : événement du journal du jeu, pour les messages « journal » seulement.
// Content : données du jeu, dont chaque traitement lit ce qui le concerne.
public sealed record EddnMessage(string Schema, string? Event, string? GameVersion, bool IsTest, JsonElement Content)
{
    private const int LiveMajorVersion = 4;
    private const string CompanionApiPrefix = "CAPI-";
    private const string LiveCompanionApiPrefix = "CAPI-Live-";

    public string Type => Event is null ? Schema : $"{Schema}/{Event}";

    // L'ancienne version du jeu (Legacy) a sa propre galaxie : ses données fausseraient les nôtres. Version absente : écarté.
    public bool IsUsable => !IsTest && GameVersion is not null && IsLiveVersion(GameVersion);

    // Donnée lue sur le serveur de Frontier par l'outil du joueur, et non dans les fichiers du jeu.
    public bool IsFromCompanionApi => GameVersion?.StartsWith(CompanionApiPrefix, StringComparison.Ordinal) ?? false;

    private static bool IsLiveVersion(string gameVersion) =>
        gameVersion.StartsWith(LiveCompanionApiPrefix, StringComparison.Ordinal)
        || (Version.TryParse(gameVersion, out var version) && version.Major >= LiveMajorVersion);
}

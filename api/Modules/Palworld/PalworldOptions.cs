namespace Tools.Api.Modules.Palworld;

public sealed class PalworldOptions
{
    public const string SectionName = "Palworld";

    public PalworldServerDataOptions ServerData { get; init; } = new();
}

// Import des snapshots que l'extracteur serveur dépose sur le disque du NAS.
public sealed class PalworldServerDataOptions
{
    // Coupé par défaut : seule la production importe. La QA partage le même dossier, l'activer
    // ferait importer chaque snapshot deux fois, dans deux bases.
    public bool Enabled { get; init; }

    // Dossier de dépôt de l'extracteur. Les fichiers importés partent dans son sous-dossier imported/.
    public string Path { get; init; } = "/data/tools_palworld_server_data_extractor/data/json";

    public int IntervalSeconds { get; init; } = 300;

    // Un fichier plus récent peut être encore en cours d'écriture par l'extracteur.
    public int MinFileAgeSeconds { get; init; } = 60;
}

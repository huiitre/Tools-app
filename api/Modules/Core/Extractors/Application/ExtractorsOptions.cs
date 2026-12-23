namespace Tools.Api.Modules.Core.Extractors.Application;

public sealed class ExtractorsOptions
{
    public const string SectionName = "Extractors";

    // Seule la prod écrit les assets, partagés avec la QA : coupé partout ailleurs.
    public bool Enabled { get; init; }

    public string StorageRoot { get; init; } = "/data/tools_assets";

    // Heure de Paris de la passe quotidienne.
    public int RunHour { get; init; } = 4;
}

namespace Tools.Api.Modules.EliteDangerous.Eddn.Application;

public sealed class EddnOptions
{
    public const string SectionName = "EliteDangerous:Eddn";

    // Coupé en QA comme les extracteurs ; là où il est vrai, le réglage des administrateurs décide.
    public bool Enabled { get; init; }
}

namespace Tools.Api.Modules.Core.Extractors.Domain;

// Un extracteur par jeu, et non par module : le module Dofus en aura deux, Dofus 3 et Retro.
public enum ExtractorCode
{
    EliteDangerous
}

public static class ExtractorCodes
{
    // Codes des routes et des manifestes ; un code publié ne se renomme jamais.
    private static readonly Dictionary<string, ExtractorCode> ByCode = new(StringComparer.OrdinalIgnoreCase)
    {
        ["elite_dangerous"] = ExtractorCode.EliteDangerous
    };

    public static ExtractorCode? Parse(string? code) =>
        code is not null && ByCode.TryGetValue(code, out var extractor) ? extractor : null;

    public static string ToCode(this ExtractorCode extractor) =>
        ByCode.First(entry => entry.Value == extractor).Key;
}

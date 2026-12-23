namespace Tools.Api.Modules.EliteDangerous.Extraction.Infrastructure.EdEngineer;

// Forme des fichiers EDEngineer/Resources/Data, champs lus seulement.
public sealed record EdEngineerBlueprintJson(
    string Type,
    string Name,
    List<string> Engineers,
    List<EdEngineerIngredientJson> Ingredients,
    List<EdEngineerEffectJson>? Effects,
    int? Grade);

public sealed record EdEngineerIngredientJson(string Name, int Size);

public sealed record EdEngineerEffectJson(string Effect, string Property, bool IsGood);

public sealed record EdEngineerEntryJson(
    string Name,
    string FormattedName,
    string Kind,
    string? Subkind,
    string? Group,
    string? Rarity,
    List<string> OriginDetails);

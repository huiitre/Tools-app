using System.Text.Json;
using Tools.Api.Modules.Palworld.Breeding.Domain;

namespace Tools.Api.UnitTests.Modules.Palworld;

// Fixtures extraites des vrais assets Palworld. Un identifiant synthétique est attribué par tribe,
// le même pour les Pals et les combinaisons : les données du jeu sans base de données.
internal static class BreedingFixtures
{
    public sealed record RawExceptionEntry(
        string ParentATribe, string? ParentAGenderCode, string ParentBTribe, string? ParentBGenderCode, string ChildTribe);

    public static readonly List<BreedingPal> AllPals = LoadAllPals();
    public static readonly Dictionary<string, long> TribeToId = AllPals.ToDictionary(pal => pal.Tribe, pal => pal.Id);
    public static readonly List<RawExceptionEntry> RawExceptions = LoadRawExceptionEntries();
    public static readonly List<BreedingExceptionEntry> ValidExceptions = LoadValidExceptions();

    public static BreedingPal ByTribe(string tribe) =>
        AllPals.FirstOrDefault(pal => pal.Tribe == tribe) ?? throw new ArgumentException($"Tribe inconnue des fixtures : {tribe}");

    private static JsonElement Read(string fileName)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Modules", "Palworld", "Fixtures", fileName);
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        return document.RootElement.Clone();
    }

    private static List<BreedingPal> LoadAllPals()
    {
        long syntheticId = 1;
        return Read("pals-breeding-fixture.json").EnumerateArray()
            .Select(pal => new BreedingPal(
                syntheticId++,
                pal.GetProperty("tribe").GetString()!,
                pal.GetProperty("tribe").GetString()!,
                NullableInt(pal, "combiRank"),
                NullableInt(pal, "combiDuplicatePriority"),
                pal.TryGetProperty("ignoreCombi", out var ignore) && ignore.ValueKind == JsonValueKind.True))
            .ToList();
    }

    private static List<RawExceptionEntry> LoadRawExceptionEntries() =>
        Read("breeding.json").EnumerateArray()
            .Select(entry => new RawExceptionEntry(
                entry.GetProperty("parentA").GetProperty("tribe").GetString()!,
                NullableString(entry.GetProperty("parentA"), "gender"),
                entry.GetProperty("parentB").GetProperty("tribe").GetString()!,
                NullableString(entry.GetProperty("parentB"), "gender"),
                entry.GetProperty("child").GetString()!))
            .ToList();

    // Seules les lignes dont les trois espèces existent dans les fixtures.
    private static List<BreedingExceptionEntry> LoadValidExceptions() =>
        RawExceptions
            .Where(e => TribeToId.ContainsKey(e.ParentATribe) && TribeToId.ContainsKey(e.ParentBTribe) && TribeToId.ContainsKey(e.ChildTribe))
            .Select(e => new BreedingExceptionEntry(
                TribeToId[e.ParentATribe], GenderCodes.FromCode(e.ParentAGenderCode),
                TribeToId[e.ParentBTribe], GenderCodes.FromCode(e.ParentBGenderCode),
                TribeToId[e.ChildTribe]))
            .ToList();

    private static int? NullableInt(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetInt32() : null;

    private static string? NullableString(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}

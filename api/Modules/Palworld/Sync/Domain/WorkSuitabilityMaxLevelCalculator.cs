namespace Tools.Api.Modules.Palworld.Sync.Domain;

// Niveau maximal de chaque aptitude de travail à 4 étoiles de condensation, plafonné à 10.
// Règle retrouvée sur 19 Pals vérifiés à la main contre paldb.cc :
// - jusqu'à 3 aptitudes : +1 chacune, et l'aptitude principale monte à +3 (seule) ou +2 (sur deux) ;
// - au-delà : +1 pour l'aptitude principale et pour les deux plus hautes des autres (à niveau égal,
//   dans l'ordre des catégories du jeu) ;
// - puis +1 pour toutes.
public static class WorkSuitabilityMaxLevelCalculator
{
    private const int MaxLevelCap = 10;

    private static readonly string[] CategoryOrder =
    [
        "EmitFlame", "Watering", "Seeding", "GenerateElectricity", "Handcraft",
        "Collection", "Deforest", "Mining", "OilExtraction", "ProductMedicine",
        "Cool", "Transport", "MonsterFarm"
    ];

    // `levelByCategory` dans l'ordre du pak : le résultat le conserve.
    public static Dictionary<string, int> ComputeMaxLevels(
        string? bestCategory,
        IReadOnlyList<KeyValuePair<string, int>> levelByCategory)
    {
        var categories = levelByCategory.Select(entry => entry.Key).ToList();
        var levels = levelByCategory.ToDictionary(entry => entry.Key, entry => entry.Value);
        var bonus = categories.ToDictionary(category => category, _ => 0);

        if (categories.Count <= 3)
        {
            foreach (var category in categories) bonus[category] = 1;

            if (bestCategory is not null && categories.Count is 1 or 2)
            {
                bonus[bestCategory] = categories.Count == 1 ? 3 : 2;
            }
        }
        else
        {
            var others = categories
                .Where(category => category != bestCategory)
                .OrderBy(category => -levels[category])
                .ThenBy(category => Array.IndexOf(CategoryOrder, category))
                .ToList();

            if (bestCategory is not null) bonus[bestCategory] = 1;
            foreach (var category in others.Take(2)) bonus[category] = 1;
        }

        return categories.ToDictionary(
            category => category,
            category => Math.Min(MaxLevelCap, levels[category] + bonus[category] + 1));
    }
}

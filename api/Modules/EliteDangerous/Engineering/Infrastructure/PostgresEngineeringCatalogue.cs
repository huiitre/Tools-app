using Dapper;
using Npgsql;
using Tools.Api.Modules.EliteDangerous.Engineering.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Infrastructure;

// Adaptateur PostgreSQL/Dapper des données de référence (tables écrites par la synchro).
public sealed class PostgresEngineeringCatalogue(NpgsqlDataSource dataSource) : IEngineeringCatalogue
{
    private const string ShipKinds = "('SHIP_BLUEPRINT', 'SHIP_EXPERIMENTAL')";
    private const string CraftKinds = "('SUIT_WEAPON_UPGRADE', 'ON_FOOT_MODIFICATION', 'SYNTHESIS', 'TECHNOLOGY_BROKER')";

    public async Task<List<Blueprint>> FindShipBlueprints()
    {
        // Une ligne de recette par grade : regroupées en un plan par type de module et nom.
        return [.. (await FindRecipes(ShipKinds))
            .GroupBy(recipe => (recipe.Row.Target, recipe.Row.Name, Experimental: recipe.Row.Kind == "SHIP_EXPERIMENTAL"))
            .Select(group => new Blueprint(group.Key.Target, group.Key.Name, group.Key.Experimental,
                [.. group.SelectMany(recipe => recipe.Row.JournalCodes).Distinct()],
                [.. group.Select(recipe => new BlueprintGrade(recipe.Row.Grade, recipe.Ingredients, recipe.Engineers, recipe.Effects))]))];
    }

    public async Task<List<CraftRecipe>> FindCraftRecipes()
    {
        return [.. (await FindRecipes(CraftKinds)).Select(recipe => new CraftRecipe(
            recipe.Row.Kind, recipe.Row.Target, recipe.Row.Name, recipe.Row.Grade, recipe.Ingredients, recipe.Engineers, recipe.Effects))];
    }

    // Un ingénieur sans position (données fixes incomplètes) ne peut pas entrer dans un trajet.
    public async Task<List<Engineer>> FindEngineers()
    {
        var unlocks = (await FindRecipes("('ENGINEER_UNLOCK')")).ToLookup(recipe => recipe.Row.Target, recipe => recipe.Ingredients);
        await using var connection = await dataSource.OpenConnectionAsync();
        var rows = await connection.QueryAsync<EngineerProfileRow>(
            """
            SELECT name AS Name, system AS System, base AS Base, x AS X, y AS Y, z AS Z, discovery AS Discovery, meeting AS Meeting,
                   unlock AS Unlock, reputation AS Reputation, COALESCE(permit_required, false) AS PermitRequired,
                   COALESCE(odyssey, false) AS Odyssey
            FROM tools_elite_dangerous.engineer
            WHERE x IS NOT NULL AND y IS NOT NULL AND z IS NOT NULL
            ORDER BY name
            """);
        return [.. rows.Select(row => new Engineer(row.Name, row.System, row.Base, new GalacticPosition(row.X, row.Y, row.Z), row.Discovery,
            row.Meeting, row.Unlock, row.Reputation, row.PermitRequired, row.Odyssey, [.. unlocks[row.Name].SelectMany(items => items)]))];
    }

    private async Task<List<Recipe>> FindRecipes(string kinds)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        using var results = await connection.QueryMultipleAsync($"""
            SELECT id AS Id, kind AS Kind, target AS Target, name AS Name, grade AS Grade,
                   journal_codes AS JournalCodes
            FROM tools_elite_dangerous.recipe
            WHERE kind IN {kinds}
            ORDER BY kind, target, name, grade NULLS FIRST;

            SELECT ri.recipe_id AS RecipeId, ri.item_symbol AS Symbol, i.name_en AS Name, i.name_fr AS NameFr, i.family AS Family,
                   i.grade AS Grade, ri.count AS Count
            FROM tools_elite_dangerous.recipe_ingredient ri
            JOIN tools_elite_dangerous.item_named i ON i.symbol = ri.item_symbol
            JOIN tools_elite_dangerous.recipe r ON r.id = ri.recipe_id AND r.kind IN {kinds}
            ORDER BY i.grade NULLS LAST, i.name_en;

            SELECT re.recipe_id AS RecipeId, e.name AS Name
            FROM tools_elite_dangerous.recipe_engineer re
            JOIN tools_elite_dangerous.engineer e ON e.id = re.engineer_id
            JOIN tools_elite_dangerous.recipe r ON r.id = re.recipe_id AND r.kind IN {kinds}
            ORDER BY e.name;

            SELECT rf.recipe_id AS RecipeId, rf.property AS Property, rf.value AS Value, rf.is_good AS IsGood
            FROM tools_elite_dangerous.recipe_effect rf
            JOIN tools_elite_dangerous.recipe r ON r.id = rf.recipe_id AND r.kind IN {kinds}
            ORDER BY rf.position;
            """);
        var recipes = (await results.ReadAsync<RecipeRow>()).ToList();
        var ingredients = (await results.ReadAsync<IngredientRow>()).ToLookup(row => row.RecipeId);
        var engineers = (await results.ReadAsync<EngineerRow>()).ToLookup(row => row.RecipeId);
        var effects = (await results.ReadAsync<EffectRow>()).ToLookup(row => row.RecipeId);

        return [.. recipes.Select(row => new Recipe(
            row,
            [.. ingredients[row.Id].Select(ingredient => new BlueprintIngredient(
                ingredient.Symbol, ingredient.Name, ingredient.NameFr, ingredient.Family, ingredient.Grade, ingredient.Count))],
            [.. engineers[row.Id].Select(engineer => engineer.Name)],
            [.. effects[row.Id].Select(effect => new BlueprintEffect(effect.Property, effect.Value, effect.IsGood))]))];
    }

    public async Task<List<ModuleInfo>> FindModules(IReadOnlyCollection<string> symbols)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        // Un symbole peut avoir des variantes « mercgear » : la version de base passe d'abord.
        var rows = await connection.QueryAsync<ModuleRow>(new CommandDefinition(
            """
            SELECT DISTINCT ON (symbol) symbol AS Symbol, name_en AS Name, name_fr AS NameFr, category AS Category, class AS Class, rating AS Rating,
                   mount AS Mount
            FROM tools_elite_dangerous.ship_module_named
            WHERE symbol = ANY(@Symbols)
            ORDER BY symbol, category = 'mercgear', fdev_id
            """,
            new { Symbols = symbols.ToArray() }));
        return [.. rows.Select(row => new ModuleInfo(row.Symbol, row.Name, row.NameFr, row.Category, row.Class, row.Rating, row.Mount))];
    }

    public async Task<List<TraderMaterial>> FindTraderMaterials()
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var rows = await connection.QueryAsync<TraderMaterialRow>("""
            SELECT symbol AS Symbol, name_en AS Name, name_fr AS NameFr, family AS Family, category AS Category, grade AS Grade
            FROM tools_elite_dangerous.item_named
            WHERE family IN ('RAW_MATERIAL', 'MANUFACTURED_MATERIAL', 'ENCODED_MATERIAL') AND grade IS NOT NULL
            """);
        return [.. rows.Select(row => new TraderMaterial(row.Symbol, row.Name, row.NameFr, row.Family, row.Category, row.Grade))];
    }

    public async Task<List<StoredItem>> FindStoredItems()
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var rows = await connection.QueryAsync<StoredItemRow>("""
            SELECT symbol AS Symbol, name_en AS Name, name_fr AS NameFr, family AS Family, grade AS Grade
            FROM tools_elite_dangerous.item_named
            WHERE family <> 'MICRO_RESOURCE'
            ORDER BY symbol
            """);
        return [.. rows.Select(row => new StoredItem(row.Symbol, row.Name, row.NameFr, row.Family, row.Grade))];
    }

    private sealed record Recipe(
        RecipeRow Row, List<BlueprintIngredient> Ingredients, List<string> Engineers, List<BlueprintEffect> Effects);

    // Classes à propriétés : Dapper y convertit SMALLINT et tableaux, ce qu'il ne fait pas pour un constructeur.
    private sealed class RecipeRow
    {
        public long Id { get; init; }
        public string Kind { get; init; } = "";
        public string Target { get; init; } = "";
        public string Name { get; init; } = "";
        public int? Grade { get; init; }
        public string[] JournalCodes { get; init; } = [];
    }

    private sealed class StoredItemRow
    {
        public string Symbol { get; init; } = "";
        public string Name { get; init; } = "";
        public string? NameFr { get; init; }
        public string Family { get; init; } = "";
        public int? Grade { get; init; }
    }

    private sealed class IngredientRow
    {
        public long RecipeId { get; init; }
        public string Symbol { get; init; } = "";
        public string Name { get; init; } = "";
        public string? NameFr { get; init; }
        public string Family { get; init; } = "";
        public int? Grade { get; init; }
        public int Count { get; init; }
    }

    private sealed class TraderMaterialRow
    {
        public string Symbol { get; init; } = "";
        public string Name { get; init; } = "";
        public string? NameFr { get; init; }
        public string Family { get; init; } = "";
        public string? Category { get; init; }
        public int Grade { get; init; }
    }

    private sealed class EngineerRow
    {
        public long RecipeId { get; init; }
        public string Name { get; init; } = "";
    }

    private sealed class EngineerProfileRow
    {
        public string Name { get; init; } = "";
        public string? System { get; init; }
        public string? Base { get; init; }
        public double X { get; init; }
        public double Y { get; init; }
        public double Z { get; init; }
        public string? Discovery { get; init; }
        public string? Meeting { get; init; }
        public string? Unlock { get; init; }
        public string? Reputation { get; init; }
        public bool PermitRequired { get; init; }
        public bool Odyssey { get; init; }
    }

    private sealed class EffectRow
    {
        public long RecipeId { get; init; }
        public string Property { get; init; } = "";
        public string Value { get; init; } = "";
        public bool IsGood { get; init; }
    }

    private sealed class ModuleRow
    {
        public string Symbol { get; init; } = "";
        public string Name { get; init; } = "";
        public string? NameFr { get; init; }
        public string Category { get; init; } = "";
        public int? Class { get; init; }
        public string? Rating { get; init; }
        public string? Mount { get; init; }
    }
}

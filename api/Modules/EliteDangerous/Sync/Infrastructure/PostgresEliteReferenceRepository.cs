using Dapper;
using Npgsql;
using Tools.Api.Modules.Core.Common.Infrastructure;
using Tools.Api.Modules.EliteDangerous.Extraction.Application.Data;
using Tools.Api.Modules.EliteDangerous.Sync.Application.Ports;

namespace Tools.Api.Modules.EliteDangerous.Sync.Infrastructure;

// Comme pour Temtem : `WHERE ... IS DISTINCT FROM excluded` évite de réécrire une ligne identique, RETURNING ne rend
// alors rien, et `xmax = 0` distingue l'insertion de la mise à jour. Toujours dans la transaction de la synchro.
public sealed class PostgresEliteReferenceRepository(PostgresSession session) : IEliteReferenceRepository
{
    public Task<EliteUpsertOutcome> UpsertItem(EliteItem item) =>
        Upsert(
            """
            INSERT INTO tools_elite_dangerous.item AS t (symbol, family, category, grade, fdev_id, origins)
            VALUES (@Symbol, @Family, @Category, @Grade, @FdevId, @Origins)
            ON CONFLICT (symbol) DO UPDATE SET
                family = excluded.family, category = excluded.category,
                grade = excluded.grade, fdev_id = excluded.fdev_id, origins = excluded.origins
            WHERE (t.family, t.category, t.grade, t.fdev_id, t.origins)
                IS DISTINCT FROM (excluded.family, excluded.category, excluded.grade, excluded.fdev_id, excluded.origins)
            RETURNING (xmax = 0)
            """,
            new
            {
                item.Symbol,
                Family = FamilyCode(item.Family),
                item.Category,
                Grade = (short?)item.Grade,
                item.FdevId,
                Origins = item.Origins.ToArray()
            });

    public Task<int> DeleteItemsExcept(IReadOnlyCollection<string> symbols) =>
        Execute("DELETE FROM tools_elite_dangerous.item WHERE symbol <> ALL(@Keys)", new { Keys = symbols.ToArray() });

    public Task<EliteUpsertOutcome> UpsertModule(EliteModule module, string textKey) =>
        Upsert(
            """
            INSERT INTO tools_elite_dangerous.ship_module AS t
                (fdev_id, symbol, category, text_key, mount, guidance, ship, class, rating, entitlement)
            VALUES (@FdevId, @Symbol, @Category, @TextKey, @Mount, @Guidance, @Ship, @Class, @Rating, @Entitlement)
            ON CONFLICT (fdev_id) DO UPDATE SET
                symbol = excluded.symbol, category = excluded.category, text_key = excluded.text_key,
                mount = excluded.mount, guidance = excluded.guidance, ship = excluded.ship,
                class = excluded.class, rating = excluded.rating, entitlement = excluded.entitlement
            WHERE (t.symbol, t.category, t.text_key, t.mount, t.guidance, t.ship, t.class, t.rating, t.entitlement)
                IS DISTINCT FROM (excluded.symbol, excluded.category, excluded.text_key, excluded.mount, excluded.guidance,
                                  excluded.ship, excluded.class, excluded.rating, excluded.entitlement)
            RETURNING (xmax = 0)
            """,
            new
            {
                module.FdevId,
                module.Symbol,
                module.Category,
                TextKey = textKey,
                module.Mount,
                module.Guidance,
                module.Ship,
                Class = (short?)module.Class,
                module.Rating,
                module.Entitlement
            });

    public Task<int> DeleteModulesExcept(IReadOnlyCollection<long> fdevIds) =>
        Execute("DELETE FROM tools_elite_dangerous.ship_module WHERE fdev_id <> ALL(@Keys)", new { Keys = fdevIds.ToArray() });

    public async Task<int> ReplaceEnglishTexts(IReadOnlyDictionary<string, string> texts)
    {
        var written = await Execute(
            """
            INSERT INTO tools_elite_dangerous.game_text AS t (key, language, text, origin)
            SELECT key, 'en', text, 'REFERENCE' FROM unnest(@Keys, @Texts) AS row (key, text)
            ON CONFLICT (key, language) DO UPDATE SET text = excluded.text, origin = excluded.origin
            WHERE (t.text, t.origin) IS DISTINCT FROM (excluded.text, excluded.origin)
            """,
            new { Keys = texts.Keys.ToArray(), Texts = texts.Values.ToArray() });
        return written + await Execute(
            "DELETE FROM tools_elite_dangerous.game_text WHERE origin = 'REFERENCE' AND key <> ALL(@Keys)", new { Keys = texts.Keys.ToArray() });
    }

    public Task<EliteUpsertOutcome> UpsertOutfitting(EliteOutfittingEntry entry) =>
        Upsert(
            """
            INSERT INTO tools_elite_dangerous.outfitting_reference AS t (kind, key, data)
            VALUES (@Kind, @Key, @Data::jsonb)
            ON CONFLICT (kind, key) DO UPDATE SET data = excluded.data
            WHERE t.data IS DISTINCT FROM excluded.data
            RETURNING (xmax = 0)
            """,
            new { Kind = OutfittingCode(entry.Kind), entry.Key, Data = entry.Data.GetRawText() });

    public Task<int> DeleteOutfittingExcept(IReadOnlyCollection<EliteOutfittingEntry> entries) =>
        Execute(
            """
            DELETE FROM tools_elite_dangerous.outfitting_reference
            WHERE (kind, key) NOT IN (SELECT * FROM unnest(@Kinds, @Keys))
            """,
            new { Kinds = entries.Select(entry => OutfittingCode(entry.Kind)).ToArray(), Keys = entries.Select(entry => entry.Key).ToArray() });

    public Task<EliteUpsertOutcome> UpsertEngineer(EliteEngineer engineer) =>
        Upsert(
            """
            INSERT INTO tools_elite_dangerous.engineer AS t
                (name, fdev_id, system, system_address, market_id, base, body, x, y, z,
                 discovery, meeting, unlock, reputation, permit_required, odyssey)
            VALUES (@Name, @FdevId, @System, @SystemAddress, @MarketId, @Base, @Body, @X, @Y, @Z,
                    @Discovery, @Meeting, @Unlock, @Reputation, @PermitRequired, @Odyssey)
            ON CONFLICT (name) DO UPDATE SET
                fdev_id = excluded.fdev_id, system = excluded.system, system_address = excluded.system_address,
                market_id = excluded.market_id, base = excluded.base, body = excluded.body,
                x = excluded.x, y = excluded.y, z = excluded.z, discovery = excluded.discovery,
                meeting = excluded.meeting, unlock = excluded.unlock, reputation = excluded.reputation,
                permit_required = excluded.permit_required, odyssey = excluded.odyssey
            WHERE (t.fdev_id, t.system, t.system_address, t.market_id, t.base, t.body, t.x, t.y, t.z,
                   t.discovery, t.meeting, t.unlock, t.reputation, t.permit_required, t.odyssey)
                IS DISTINCT FROM
                  (excluded.fdev_id, excluded.system, excluded.system_address, excluded.market_id, excluded.base,
                   excluded.body, excluded.x, excluded.y, excluded.z, excluded.discovery, excluded.meeting,
                   excluded.unlock, excluded.reputation, excluded.permit_required, excluded.odyssey)
            RETURNING (xmax = 0)
            """,
            engineer);

    public async Task<Dictionary<string, long>> EnsureEngineers(IReadOnlyCollection<string> names)
    {
        await Execute(
            "INSERT INTO tools_elite_dangerous.engineer (name) SELECT unnest(@Names) ON CONFLICT (name) DO NOTHING",
            new { Names = names.ToArray() });
        var rows = await Connection().QueryAsync<(string Name, long Id)>(
            new CommandDefinition("SELECT name, id FROM tools_elite_dangerous.engineer", transaction: session.Transaction));
        return rows.ToDictionary(row => row.Name, row => row.Id);
    }

    public Task<int> DeleteEngineersExcept(IReadOnlyCollection<string> names) =>
        Execute("DELETE FROM tools_elite_dangerous.engineer WHERE name <> ALL(@Keys)", new { Keys = names.ToArray() });

    public async Task<(long Id, bool Created, bool Updated)> UpsertRecipe(EliteRecipe recipe)
    {
        var parameters = new
        {
            Kind = KindCode(recipe.Kind), recipe.Target, recipe.Name, Grade = (short?)recipe.Grade,
            Codes = recipe.JournalCodes.ToArray()
        };
        // Aucune ligne rendue quand rien n'a changé : l'identifiant est alors relu.
        var written = await Connection().QuerySingleOrDefaultAsync<WrittenRecipe>(new CommandDefinition(
            """
            INSERT INTO tools_elite_dangerous.recipe (kind, target, name, grade, journal_codes)
            VALUES (@Kind, @Target, @Name, @Grade, @Codes)
            ON CONFLICT ON CONSTRAINT uq_elite_recipe DO UPDATE SET journal_codes = excluded.journal_codes
            WHERE recipe.journal_codes IS DISTINCT FROM excluded.journal_codes
            RETURNING id, (xmax = 0) AS created
            """,
            parameters,
            session.Transaction));
        if (written is not null)
        {
            return (written.Id, written.Created, !written.Created);
        }

        var existing = await Connection().QuerySingleAsync<long>(new CommandDefinition(
            """
            SELECT id FROM tools_elite_dangerous.recipe
            WHERE kind = @Kind AND target = @Target AND name = @Name AND grade IS NOT DISTINCT FROM @Grade
            """,
            parameters,
            session.Transaction));
        return (existing, false, false);
    }

    public Task<int> DeleteRecipesExcept(IReadOnlyCollection<long> ids) =>
        Execute("DELETE FROM tools_elite_dangerous.recipe WHERE id <> ALL(@Keys)", new { Keys = ids.ToArray() });

    public async Task<int> ReplaceIngredients(IReadOnlyCollection<(long RecipeId, RecipeIngredient Ingredient)> ingredients)
    {
        await Execute("DELETE FROM tools_elite_dangerous.recipe_ingredient", null);
        return await Execute(
            """
            INSERT INTO tools_elite_dangerous.recipe_ingredient (recipe_id, item_symbol, count)
            SELECT * FROM unnest(@RecipeIds, @Symbols, @Counts)
            """,
            new
            {
                RecipeIds = ingredients.Select(row => row.RecipeId).ToArray(),
                Symbols = ingredients.Select(row => row.Ingredient.Symbol).ToArray(),
                Counts = ingredients.Select(row => row.Ingredient.Count).ToArray()
            });
    }

    public async Task<int> ReplaceRecipeEngineers(IReadOnlyCollection<(long RecipeId, long EngineerId)> links)
    {
        await Execute("DELETE FROM tools_elite_dangerous.recipe_engineer", null);
        return await Execute(
            """
            INSERT INTO tools_elite_dangerous.recipe_engineer (recipe_id, engineer_id)
            SELECT * FROM unnest(@RecipeIds, @EngineerIds)
            """,
            new
            {
                RecipeIds = links.Select(row => row.RecipeId).ToArray(),
                EngineerIds = links.Select(row => row.EngineerId).ToArray()
            });
    }

    public async Task<int> ReplaceEffects(IReadOnlyCollection<(long RecipeId, int Position, RecipeEffect Effect)> effects)
    {
        await Execute("DELETE FROM tools_elite_dangerous.recipe_effect", null);
        return await Execute(
            """
            INSERT INTO tools_elite_dangerous.recipe_effect (recipe_id, position, property, value, is_good)
            SELECT * FROM unnest(@RecipeIds, @Positions, @Properties, @Values, @IsGood)
            """,
            new
            {
                RecipeIds = effects.Select(row => row.RecipeId).ToArray(),
                Positions = effects.Select(row => (short)row.Position).ToArray(),
                Properties = effects.Select(row => row.Effect.Property).ToArray(),
                Values = effects.Select(row => row.Effect.Value).ToArray(),
                IsGood = effects.Select(row => row.Effect.IsGood).ToArray()
            });
    }

    // Codes stockés en base, contrôlés par les CHECK de V2.92.0.
    private static string FamilyCode(ItemFamily family) => family switch
    {
        ItemFamily.RawMaterial => "RAW_MATERIAL",
        ItemFamily.ManufacturedMaterial => "MANUFACTURED_MATERIAL",
        ItemFamily.EncodedMaterial => "ENCODED_MATERIAL",
        ItemFamily.Commodity => "COMMODITY",
        ItemFamily.RareCommodity => "RARE_COMMODITY",
        ItemFamily.MicroResource => "MICRO_RESOURCE",
        _ => throw new ArgumentOutOfRangeException(nameof(family), family, null)
    };

    private static string OutfittingCode(OutfittingKind kind) => kind switch
    {
        OutfittingKind.Shipyard => "SHIPYARD",
        OutfittingKind.Ship => "SHIP",
        OutfittingKind.ShipSlots => "SHIP_SLOTS",
        OutfittingKind.Module => "MODULE",
        OutfittingKind.Blueprint => "BLUEPRINT",
        OutfittingKind.Special => "SPECIAL",
        OutfittingKind.ModifierAction => "MODIFIER_ACTION",
        OutfittingKind.Modification => "MODIFICATION",
        OutfittingKind.ModuleModifications => "MODULE_MODIFICATIONS",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
    };

    private static string KindCode(RecipeKind kind) => kind switch
    {
        RecipeKind.ShipBlueprint => "SHIP_BLUEPRINT",
        RecipeKind.ShipExperimental => "SHIP_EXPERIMENTAL",
        RecipeKind.Synthesis => "SYNTHESIS",
        RecipeKind.TechnologyBroker => "TECHNOLOGY_BROKER",
        RecipeKind.EngineerUnlock => "ENGINEER_UNLOCK",
        RecipeKind.SuitWeaponUpgrade => "SUIT_WEAPON_UPGRADE",
        RecipeKind.OnFootModification => "ON_FOOT_MODIFICATION",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
    };

    private async Task<EliteUpsertOutcome> Upsert(string sql, object parameters)
    {
        var inserted = await Connection().QuerySingleOrDefaultAsync<bool?>(
            new CommandDefinition(sql, parameters, session.Transaction));
        return inserted switch
        {
            true => EliteUpsertOutcome.Created,
            false => EliteUpsertOutcome.Updated,
            null => EliteUpsertOutcome.Unchanged
        };
    }

    private Task<int> Execute(string sql, object? parameters) =>
        Connection().ExecuteAsync(new CommandDefinition(sql, parameters, session.Transaction));

    private NpgsqlConnection Connection() => session.Connection
        ?? throw new InvalidOperationException("Aucune transaction PostgreSQL n'est ouverte.");

    private sealed record WrittenRecipe(long Id, bool Created);
}

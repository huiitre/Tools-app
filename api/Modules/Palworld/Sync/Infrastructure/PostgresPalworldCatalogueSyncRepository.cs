using Dapper;
using Npgsql;
using Tools.Api.Modules.Core.Common.Infrastructure;
using Tools.Api.Modules.Palworld.Sync.Application.Data;
using Tools.Api.Modules.Palworld.Sync.Application.Ports;

namespace Tools.Api.Modules.Palworld.Sync.Infrastructure;

// Écritures de la synchronisation Palworld. Toutes passent par la transaction du use case : la
// synchronisation est indivisible, il n'y a pas de mode « une ligne à la fois ».
public sealed class PostgresPalworldCatalogueSyncRepository(PostgresSession session) : IPalworldCatalogueSyncRepository
{
    public Task<long> UpsertItem(ItemSyncData item) =>
        Scalar<long>(
            """
            INSERT INTO tools_palworld.item (slug, name, icon_url, price, max_stack_count, category)
            VALUES (@Slug, @Name, @IconUrl, @Price, @MaxStackCount, @Category)
            ON CONFLICT (slug) DO UPDATE SET
                name = EXCLUDED.name, icon_url = EXCLUDED.icon_url,
                price = EXCLUDED.price, max_stack_count = EXCLUDED.max_stack_count, category = EXCLUDED.category
            RETURNING id
            """,
            item);

    public Task<List<ElementRef>> FindAllElements() =>
        Query<ElementRef>(
            """
            SELECT id AS Id, external_code AS ExternalCode, code AS Code, name AS Name, icon_url AS IconUrl
            FROM tools_palworld.element
            """);

    public Task<long> InsertElement(ElementSyncData element) =>
        Scalar<long>(
            """
            INSERT INTO tools_palworld.element (external_code, code, name, icon_url)
            VALUES (@ExternalCode, @Code, @Name, @IconUrl)
            RETURNING id
            """,
            element);

    public Task UpdateElement(long id, ElementSyncData element) =>
        Execute(
            "UPDATE tools_palworld.element SET code = @Code, name = @Name, icon_url = @IconUrl WHERE id = @Id",
            new { Id = id, element.Code, element.Name, element.IconUrl });

    public Task DeleteElement(long id) =>
        Execute("DELETE FROM tools_palworld.element WHERE id = @Id", new { Id = id });

    public Task<List<WorkSuitabilityRef>> FindAllWorkSuitabilities() =>
        Query<WorkSuitabilityRef>(
            """
            SELECT id AS Id, external_code AS ExternalCode, slug AS Slug, name AS Name, icon_url AS IconUrl
            FROM tools_palworld.work_suitability
            """);

    public Task<long> InsertWorkSuitability(WorkSuitabilitySyncData workSuitability) =>
        Scalar<long>(
            """
            INSERT INTO tools_palworld.work_suitability (external_code, slug, name, icon_url)
            VALUES (@ExternalCode, @Slug, @Name, @IconUrl)
            RETURNING id
            """,
            workSuitability);

    public Task UpdateWorkSuitability(long id, WorkSuitabilitySyncData workSuitability) =>
        Execute(
            "UPDATE tools_palworld.work_suitability SET slug = @Slug, name = @Name, icon_url = @IconUrl WHERE id = @Id",
            new { Id = id, workSuitability.Slug, workSuitability.Name, workSuitability.IconUrl });

    public Task DeleteWorkSuitability(long id) =>
        Execute("DELETE FROM tools_palworld.work_suitability WHERE id = @Id", new { Id = id });

    public Task<List<WorkPriorityRef>> FindAllWorkPriorities() =>
        Query<WorkPriorityRef>(
            """
            SELECT id AS Id, code AS Code, name AS Name, icon_url AS IconUrl,
                   work_suitability_id AS WorkSuitabilityId, priority::int AS Priority
            FROM tools_palworld.work_priority
            """);

    public Task InsertWorkPriority(WorkPrioritySyncData workPriority, long? workSuitabilityId) =>
        Execute(
            """
            INSERT INTO tools_palworld.work_priority (code, name, icon_url, work_suitability_id, priority)
            VALUES (@Code, @Name, @IconUrl, @WorkSuitabilityId, @Priority)
            """,
            new { workPriority.Code, workPriority.Name, workPriority.IconUrl, WorkSuitabilityId = workSuitabilityId, workPriority.Priority });

    public Task UpdateWorkPriority(long id, WorkPrioritySyncData workPriority, long? workSuitabilityId) =>
        Execute(
            """
            UPDATE tools_palworld.work_priority
            SET name = @Name, icon_url = @IconUrl, work_suitability_id = @WorkSuitabilityId, priority = @Priority
            WHERE id = @Id
            """,
            new { Id = id, workPriority.Name, workPriority.IconUrl, WorkSuitabilityId = workSuitabilityId, workPriority.Priority });

    public Task DeleteWorkPriority(long id) =>
        Execute("DELETE FROM tools_palworld.work_priority WHERE id = @Id", new { Id = id });

    public Task<List<SkillRef>> FindAllSkills() =>
        Query<SkillRef>(
            """
            SELECT id AS Id, slug AS Slug, category AS Category, name AS Name, icon_url AS IconUrl,
                   element_id AS ElementId, cooldown AS Cooldown, power AS Power,
                   status_effect AS StatusEffect, description AS Description
            FROM tools_palworld.skill
            """);

    public Task<long> InsertSkill(SkillSyncData skill, long? elementId) =>
        Scalar<long>(
            """
            INSERT INTO tools_palworld.skill (slug, category, name, icon_url, element_id, cooldown, power, status_effect, description)
            VALUES (@Slug, @Category, @Name, @IconUrl, @ElementId, @Cooldown, @Power, @StatusEffect, @Description)
            RETURNING id
            """,
            new
            {
                skill.Slug, skill.Category, skill.Name, skill.IconUrl, ElementId = elementId,
                skill.Cooldown, skill.Power, skill.StatusEffect, skill.Description
            });

    public Task UpdateSkill(long id, SkillSyncData skill, long? elementId) =>
        Execute(
            """
            UPDATE tools_palworld.skill
            SET category = @Category, name = @Name, icon_url = @IconUrl, element_id = @ElementId, cooldown = @Cooldown,
                power = @Power, status_effect = @StatusEffect, description = @Description, updated_at = now()
            WHERE id = @Id
            """,
            new
            {
                Id = id, skill.Category, skill.Name, skill.IconUrl, ElementId = elementId,
                skill.Cooldown, skill.Power, skill.StatusEffect, skill.Description
            });

    public Task DeleteSkill(long id) =>
        Execute("DELETE FROM tools_palworld.skill WHERE id = @Id", new { Id = id });

    // « paldb_cc » : code historique de la source, conservé tel quel pour ne pas dédoubler les lignes.
    public Task UpsertSkillSource(long skillId, SkillSyncData skill) =>
        Execute(
            """
            INSERT INTO tools_palworld.skill_source (skill_id, source_code, external_slug, external_url, raw_payload, fetched_at)
            VALUES (@SkillId, 'paldb_cc', @Slug, @SourceUrl, @RawPayloadJson::jsonb, @FetchedAt)
            ON CONFLICT (skill_id, source_code)
            DO UPDATE SET external_slug = EXCLUDED.external_slug, external_url = EXCLUDED.external_url,
                raw_payload = EXCLUDED.raw_payload, fetched_at = EXCLUDED.fetched_at
            """,
            new { SkillId = skillId, skill.Slug, skill.SourceUrl, skill.RawPayloadJson, FetchedAt = Utc(skill.FetchedAt) });

    public Task<List<string>> FindAllPassiveSkillIds() =>
        Query<string>("SELECT id FROM tools_palworld.passive_skill");

    public Task UpsertPassiveSkill(PassiveSkillSyncData passiveSkill) =>
        Execute(
            """
            INSERT INTO tools_palworld.passive_skill
                (id, name, description, rank, rank_icon_url, is_negative, is_world_tree, raw_payload)
            VALUES (@Id, @Name, @Description, @Rank, @RankIconUrl, @Negative, @WorldTree, @RawPayloadJson::jsonb)
            ON CONFLICT (id) DO UPDATE
            SET name = EXCLUDED.name, description = EXCLUDED.description, rank = EXCLUDED.rank,
                rank_icon_url = EXCLUDED.rank_icon_url, is_negative = EXCLUDED.is_negative,
                is_world_tree = EXCLUDED.is_world_tree, raw_payload = EXCLUDED.raw_payload, updated_at = now()
            """,
            passiveSkill);

    public Task DeletePassiveSkill(string id) =>
        Execute("DELETE FROM tools_palworld.passive_skill WHERE id = @Id", new { Id = id });

    public Task<List<PalRef>> FindAllPals() =>
        Query<PalRef>(
            """
            SELECT id AS Id, tribe AS Tribe, paldex_index AS PaldexIndex, name AS Name, size AS Size,
                   rarity::int AS Rarity, base_hp AS BaseHp, base_attack AS BaseAttack, base_defense AS BaseDefense,
                   base_work_speed AS BaseWorkSpeed, base_support AS BaseSupport, run_speed AS RunSpeed,
                   ride_sprint_speed AS RideSprintSpeed, capture_rate_correct AS CaptureRateCorrect,
                   male_probability AS MaleProbability, combi_rank AS CombiRank,
                   combi_duplicate_priority AS CombiDuplicatePriority, ignore_combi AS IgnoreCombi, price AS Price,
                   best_work_suitability_label AS BestWorkSuitabilityLabel, image_url AS ImageUrl,
                   description AS Description
            FROM tools_palworld.pal
            """);

    // paldex_suffix, food_amount et la jauge de nourriture viennent de l'ancien scraper : le pak
    // n'en dit rien, ils naissent vides et ne sont jamais réécrits.
    public Task<long> InsertPal(PalSyncData pal) =>
        Scalar<long>(
            """
            INSERT INTO tools_palworld.pal
                (tribe, paldex_index, paldex_suffix, name, image_url, description, size, rarity,
                 base_hp, base_attack, base_defense, base_work_speed, base_support, food_amount, run_speed,
                 ride_sprint_speed, capture_rate_correct, male_probability, combi_rank, combi_duplicate_priority,
                 ignore_combi, price, best_work_suitability_label, food_gauge_filled, food_gauge_empty, food_gauge_icon_url)
            VALUES (@Tribe, @PaldexIndex, NULL, @Name, @ImageUrl, @Description, @Size, @Rarity,
                    @BaseHp, @BaseAttack, @BaseDefense, @BaseWorkSpeed, @BaseSupport, NULL, @RunSpeed,
                    @RideSprintSpeed, @CaptureRateCorrect, @MaleProbability, @CombiRank, @CombiDuplicatePriority,
                    @IgnoreCombi, @Price, @BestWorkSuitabilityLabel, NULL, NULL, NULL)
            RETURNING id
            """,
            PalParameters(pal));

    public Task UpdatePal(long id, PalSyncData pal)
    {
        var parameters = PalParameters(pal);
        parameters.Add("Id", id);

        return Execute(
            """
            UPDATE tools_palworld.pal
            SET paldex_index = @PaldexIndex, name = @Name, image_url = @ImageUrl, description = @Description, size = @Size,
                rarity = @Rarity, base_hp = @BaseHp, base_attack = @BaseAttack, base_defense = @BaseDefense,
                base_work_speed = @BaseWorkSpeed, base_support = @BaseSupport, run_speed = @RunSpeed,
                ride_sprint_speed = @RideSprintSpeed, capture_rate_correct = @CaptureRateCorrect,
                male_probability = @MaleProbability, combi_rank = @CombiRank,
                combi_duplicate_priority = @CombiDuplicatePriority, ignore_combi = @IgnoreCombi, price = @Price,
                best_work_suitability_label = @BestWorkSuitabilityLabel, updated_at = now()
            WHERE id = @Id
            """,
            parameters);
    }

    // Un snapshot serveur peut encore référencer une espèce disparue du catalogue : la supprimer
    // casserait la clé étrangère et annulerait toute la synchronisation.
    public Task DeletePal(long id) =>
        Execute(
            """
            DELETE FROM tools_palworld.pal
            WHERE id = @Id
              AND NOT EXISTS (SELECT 1 FROM tools_palworld.pal_instance pi WHERE pi.pal_id = tools_palworld.pal.id)
            """,
            new { Id = id });

    public Task UpsertPalSource(long palId, PalSyncData pal) =>
        Execute(
            """
            INSERT INTO tools_palworld.pal_source (pal_id, source_code, external_slug, external_url, raw_payload, fetched_at)
            VALUES (@PalId, 'palworld_pak', @Tribe, NULL, @RawPayloadJson::jsonb, @FetchedAt)
            ON CONFLICT (pal_id, source_code)
            DO UPDATE SET external_slug = EXCLUDED.external_slug, external_url = EXCLUDED.external_url,
                raw_payload = EXCLUDED.raw_payload, fetched_at = EXCLUDED.fetched_at
            """,
            new { PalId = palId, pal.Tribe, pal.RawPayloadJson, FetchedAt = Utc(pal.FetchedAt) });

    public async Task DeleteAllPalChildren()
    {
        await Execute("DELETE FROM tools_palworld.pal_element", null);
        await Execute("DELETE FROM tools_palworld.pal_work_suitability", null);
        await Execute("DELETE FROM tools_palworld.pal_active_skill", null);
        await Execute("DELETE FROM tools_palworld.pal_passive_skill", null);
        await Execute("DELETE FROM tools_palworld.pal_drop", null);
    }

    public async Task SavePalElements(long palId, PalSyncData pal, IReadOnlyDictionary<string, long> elementIdByPalElementType)
    {
        foreach (var element in pal.Elements)
        {
            if (element.ElementName is null || !elementIdByPalElementType.TryGetValue(element.ElementName, out var elementId)) continue;

            await Execute(
                """
                INSERT INTO tools_palworld.pal_element (pal_id, element_id, sort_order)
                VALUES (@PalId, @ElementId, @SortOrder)
                ON CONFLICT (pal_id, element_id) DO NOTHING
                """,
                new { PalId = palId, ElementId = elementId, element.SortOrder });
        }
    }

    // star_segments / empty_segments : jauge visuelle de l'ancien scraper, sans équivalent dans le pak.
    public async Task SavePalWorkSuitabilities(long palId, PalSyncData pal, IReadOnlyDictionary<string, long> workSuitabilityIdBySlug)
    {
        foreach (var workSuitability in pal.WorkSuitabilities)
        {
            if (!workSuitabilityIdBySlug.TryGetValue(workSuitability.Slug, out var workSuitabilityId)) continue;

            await Execute(
                """
                INSERT INTO tools_palworld.pal_work_suitability
                    (pal_id, work_suitability_id, level, max_level, star_segments, empty_segments, is_priority)
                VALUES (@PalId, @WorkSuitabilityId, @Level, @MaxLevel, NULL, NULL, @Priority)
                ON CONFLICT (pal_id, work_suitability_id) DO NOTHING
                """,
                new { PalId = palId, WorkSuitabilityId = workSuitabilityId, workSuitability.Level, workSuitability.MaxLevel, workSuitability.Priority });
        }
    }

    public async Task SavePalActiveSkills(long palId, PalSyncData pal, IReadOnlyDictionary<string, long> skillIdBySlug)
    {
        foreach (var skill in pal.ActiveSkills)
        {
            if (skill.SkillName is null || !skillIdBySlug.TryGetValue(skill.SkillName, out var skillId)) continue;

            await Execute(
                """
                INSERT INTO tools_palworld.pal_active_skill (pal_id, skill_id, unlock_level, sort_order)
                VALUES (@PalId, @SkillId, @UnlockLevel, @SortOrder)
                ON CONFLICT (pal_id, skill_id, unlock_level) DO NOTHING
                """,
                new { PalId = palId, SkillId = skillId, skill.UnlockLevel, skill.SortOrder });
        }
    }

    public async Task SavePalPassiveSkills(long palId, PalSyncData pal)
    {
        foreach (var passive in pal.PassiveSkills)
        {
            await Execute(
                """
                INSERT INTO tools_palworld.pal_passive_skill (pal_id, name, tooltip, rank_icon_url)
                VALUES (@PalId, @Name, NULL, NULL)
                """,
                new { PalId = palId, passive.Name });
        }
    }

    public async Task SavePalDrops(long palId, PalSyncData pal)
    {
        foreach (var drop in pal.Drops)
        {
            if (drop.ItemSlug is null) continue;

            var itemId = await FindOrCreateItem(drop.ItemSlug);
            await Execute(
                """
                INSERT INTO tools_palworld.pal_drop
                    (pal_id, item_id, quantity_min, quantity_max, probability_percent, level_label, sort_order)
                VALUES (@PalId, @ItemId, @QuantityMin, @QuantityMax, @ProbabilityPercent, @LevelLabel, @SortOrder)
                ON CONFLICT (pal_id, item_id, sort_order) DO NOTHING
                """,
                new
                {
                    PalId = palId, ItemId = itemId, drop.QuantityMin, drop.QuantityMax,
                    drop.ProbabilityPercent, drop.LevelLabel, drop.SortOrder
                });
        }
    }

    public Task DeleteAllBreedingExceptions() =>
        Execute("DELETE FROM tools_palworld.breeding_exception", null);

    public async Task<bool> InsertBreedingException(
        long parentAPalId, string? parentAGender, long parentBPalId, string? parentBGender, long childPalId)
    {
        var inserted = await Execute(
            """
            INSERT INTO tools_palworld.breeding_exception
                (parent_a_pal_id, parent_a_gender, parent_b_pal_id, parent_b_gender, child_pal_id)
            VALUES (@ParentAPalId, @ParentAGender, @ParentBPalId, @ParentBGender, @ChildPalId)
            ON CONFLICT (parent_a_pal_id, parent_a_gender, parent_b_pal_id, parent_b_gender) DO NOTHING
            """,
            new
            {
                ParentAPalId = parentAPalId, ParentAGender = parentAGender,
                ParentBPalId = parentBPalId, ParentBGender = parentBGender, ChildPalId = childPalId
            });

        return inserted > 0;
    }

    public Task<long> UpsertMerchant(MerchantSyncData merchant) =>
        Scalar<long>(
            """
            INSERT INTO tools_palworld.merchant (external_id, code, name, portrait_url, restock_minute, currency_item_id)
            VALUES (@ExternalId, @Code, @Name, @PortraitUrl, @RestockMinute, @CurrencyItemId)
            ON CONFLICT (external_id) DO UPDATE SET
                code = EXCLUDED.code, name = EXCLUDED.name, portrait_url = EXCLUDED.portrait_url,
                restock_minute = EXCLUDED.restock_minute, currency_item_id = EXCLUDED.currency_item_id
            RETURNING id
            """,
            new
            {
                merchant.ExternalId, merchant.Code, merchant.Name, merchant.PortraitUrl,
                merchant.RestockMinute, merchant.CurrencyItemId
            });

    public Task DeleteMerchantOffers(long merchantId) =>
        Execute("DELETE FROM tools_palworld.merchant_offer WHERE merchant_id = @MerchantId", new { MerchantId = merchantId });

    public async Task<bool> InsertMerchantOffer(long merchantId, long itemId, MerchantOfferSyncData offer)
    {
        var inserted = await Execute(
            """
            INSERT INTO tools_palworld.merchant_offer (merchant_id, item_id, price, quantity_per_purchase, product_type)
            VALUES (@MerchantId, @ItemId, @Price, @QuantityPerPurchase, @ProductType)
            ON CONFLICT (merchant_id, item_id) DO NOTHING
            """,
            new { MerchantId = merchantId, ItemId = itemId, offer.Price, offer.QuantityPerPurchase, offer.ProductType });

        return inserted > 0;
    }

    public Task<int> DeleteMerchantsNotIn(IReadOnlyCollection<string> externalIds) =>
        externalIds.Count == 0
            ? Execute("DELETE FROM tools_palworld.merchant", null)
            : Execute(
                "DELETE FROM tools_palworld.merchant WHERE NOT (external_id = ANY (@ExternalIds))",
                new { ExternalIds = externalIds.ToArray() });

    // Les drops résolvent un objet déjà synchronisé par le catalogue ; l'insertion ne sert qu'au
    // slug absent d'items.json, et n'écrase jamais un nom traduit par le slug brut.
    private async Task<long> FindOrCreateItem(string slug)
    {
        var inserted = await Query<long>(
            """
            INSERT INTO tools_palworld.item (slug, name, icon_url)
            VALUES (@Slug, @Slug, NULL)
            ON CONFLICT (slug) DO NOTHING
            RETURNING id
            """,
            new { Slug = slug });

        return inserted.Count > 0
            ? inserted[0]
            : await Scalar<long>("SELECT id FROM tools_palworld.item WHERE slug = @Slug", new { Slug = slug });
    }

    private static DynamicParameters PalParameters(PalSyncData pal)
    {
        var parameters = new DynamicParameters();
        parameters.AddDynamicParams(new
        {
            pal.Tribe, pal.PaldexIndex, pal.Name, pal.ImageUrl, pal.Description, pal.Size, pal.Rarity,
            pal.BaseHp, pal.BaseAttack, pal.BaseDefense, pal.BaseWorkSpeed, pal.BaseSupport, pal.RunSpeed,
            pal.RideSprintSpeed, pal.CaptureRateCorrect, pal.MaleProbability, pal.CombiRank,
            pal.CombiDuplicatePriority, pal.IgnoreCombi, pal.Price, pal.BestWorkSuitabilityLabel
        });

        return parameters;
    }

    private static DateTime Utc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);

    private NpgsqlConnection Connection() => session.Connection
        ?? throw new InvalidOperationException("La synchronisation Palworld exige une transaction ouverte.");

    private async Task<List<T>> Query<T>(string sql, object? parameters = null) =>
        (await Connection().QueryAsync<T>(new CommandDefinition(sql, parameters, session.Transaction))).ToList();

    private Task<T> Scalar<T>(string sql, object parameters) =>
        Connection().QuerySingleAsync<T>(new CommandDefinition(sql, parameters, session.Transaction));

    private Task<int> Execute(string sql, object? parameters) =>
        Connection().ExecuteAsync(new CommandDefinition(sql, parameters, session.Transaction));
}

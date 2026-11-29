using Dapper;
using Npgsql;
using Tools.Api.Modules.Palworld.Catalog.Application.Ports;
using Tools.Api.Modules.Palworld.Catalog.Application.Views;

namespace Tools.Api.Modules.Palworld.Catalog.Infrastructure;

// La Paldex entière : une requête par collection rattachée, regroupée en mémoire par Pal, plutôt
// qu'une requête par Pal.
public sealed class PostgresPalCatalogRepository(NpgsqlDataSource dataSource) : IPalCatalogRepository
{
    public async Task<List<PalListItemView>> FindAll()
    {
        await using var connection = await dataSource.OpenConnectionAsync();

        var elements = (await connection.QueryAsync<ElementRow>("""
            SELECT pe.pal_id AS PalId, e.id AS Id, e.name AS Name, e.icon_url AS IconUrl
            FROM tools_palworld.pal_element pe
            JOIN tools_palworld.element e ON e.id = pe.element_id
            ORDER BY pe.pal_id, pe.sort_order
            """))
            .GroupBy(row => row.PalId)
            .ToDictionary(group => group.Key, group => group
                .Select(row => new ElementSummaryView(row.Id, row.Name, row.IconUrl))
                .ToList());

        var workSuitabilities = (await connection.QueryAsync<WorkSuitabilityRow>("""
            SELECT pws.pal_id AS PalId, ws.id AS Id, ws.slug AS Slug, ws.name AS Name, ws.icon_url AS IconUrl,
                   pws.level AS Level, pws.max_level AS MaxLevel, pws.star_segments AS StarSegments,
                   pws.empty_segments AS EmptySegments, pws.is_priority AS IsPriority
            FROM tools_palworld.pal_work_suitability pws
            JOIN tools_palworld.work_suitability ws ON ws.id = pws.work_suitability_id
            ORDER BY pws.pal_id, pws.level DESC
            """))
            .GroupBy(row => row.PalId)
            .ToDictionary(group => group.Key, group => group
                .Select(row => new WorkSuitabilitySummaryView(
                    row.Id, row.Slug, row.Name, row.IconUrl, row.Level, row.MaxLevel,
                    row.StarSegments, row.EmptySegments, row.IsPriority))
                .ToList());

        var passiveSkills = (await connection.QueryAsync<PassiveSkillRow>("""
            SELECT pal_id AS PalId, id AS Id, name AS Name, tooltip AS Tooltip, rank_icon_url AS RankIconUrl
            FROM tools_palworld.pal_passive_skill
            ORDER BY pal_id, id
            """))
            .GroupBy(row => row.PalId)
            .ToDictionary(group => group.Key, group => group
                .Select(row => new PassiveSkillSummaryView(row.Id, row.Name, row.Tooltip, row.RankIconUrl))
                .ToList());

        var activeSkills = (await connection.QueryAsync<ActiveSkillRow>("""
            SELECT pas.pal_id AS PalId, pas.unlock_level AS UnlockLevel,
                   s.id AS SkillId, s.slug AS SkillSlug, s.category AS SkillCategory, s.name AS SkillName,
                   s.icon_url AS SkillIconUrl, s.cooldown AS SkillCooldown, s.power AS SkillPower,
                   s.status_effect AS SkillStatusEffect, s.description AS SkillDescription,
                   e.id AS ElementId, e.name AS ElementName, e.icon_url AS ElementIconUrl
            FROM tools_palworld.pal_active_skill pas
            JOIN tools_palworld.skill s ON s.id = pas.skill_id
            LEFT JOIN tools_palworld.element e ON e.id = s.element_id
            ORDER BY pas.pal_id, pas.sort_order
            """))
            .GroupBy(row => row.PalId)
            .ToDictionary(group => group.Key, group => group
                .Select(row => new ActiveSkillSummaryView(
                    row.SkillId, row.SkillSlug, row.SkillCategory, row.SkillName, row.SkillIconUrl,
                    row.ElementId is { } elementId
                        ? new ElementSummaryView(elementId, row.ElementName!, row.ElementIconUrl)
                        : null,
                    row.SkillCooldown, row.SkillPower, row.SkillStatusEffect, row.SkillDescription, row.UnlockLevel))
                .ToList());

        var partnerSkillRanks = (await connection.QueryAsync<PartnerSkillRankRow>("""
            SELECT pal_id AS PalId, sort_order AS SortOrder, level_label AS LevelLabel, detail AS Detail
            FROM tools_palworld.pal_partner_skill_rank
            ORDER BY pal_id, sort_order
            """))
            .GroupBy(row => row.PalId)
            .ToDictionary(group => group.Key, group => group
                .Select(row => new PartnerSkillRankSummaryView(row.SortOrder, row.LevelLabel, row.Detail))
                .ToList());

        var partnerSkills = (await connection.QueryAsync<PartnerSkillRow>("""
            SELECT pal_id AS PalId, title AS Title, description AS Description, icon_url AS IconUrl
            FROM tools_palworld.pal_partner_skill
            """))
            .ToDictionary(row => row.PalId, row => new PartnerSkillSummaryView(
                row.Title, row.Description, row.IconUrl, partnerSkillRanks.GetValueOrDefault(row.PalId) ?? []));

        var drops = (await connection.QueryAsync<DropRow>("""
            SELECT pd.pal_id AS PalId, i.id AS ItemId, i.slug AS ItemSlug, i.name AS ItemName, i.icon_url AS ItemIconUrl,
                   pd.quantity_min AS QuantityMin, pd.quantity_max AS QuantityMax,
                   pd.probability_percent AS ProbabilityPercent, pd.level_label AS LevelLabel
            FROM tools_palworld.pal_drop pd
            JOIN tools_palworld.item i ON i.id = pd.item_id
            ORDER BY pd.pal_id, pd.sort_order
            """))
            .GroupBy(row => row.PalId)
            .ToDictionary(group => group.Key, group => group
                .Select(row => new DropSummaryView(
                    row.ItemId, row.ItemSlug, row.ItemName, row.ItemIconUrl,
                    row.QuantityMin, row.QuantityMax, row.ProbabilityPercent, row.LevelLabel))
                .ToList());

        var pals = await connection.QueryAsync<PalRow>("""
            SELECT id AS Id, tribe AS Tribe, paldex_index AS PaldexIndex, paldex_suffix AS PaldexSuffix, name AS Name,
                   image_url AS ImageUrl, description AS Description, rarity AS Rarity, size AS Size,
                   base_hp AS BaseHp, base_attack AS BaseAttack, base_defense AS BaseDefense,
                   base_work_speed AS BaseWorkSpeed, base_support AS BaseSupport, food_amount AS FoodAmount,
                   run_speed AS RunSpeed, ride_sprint_speed AS RideSprintSpeed,
                   capture_rate_correct AS CaptureRateCorrect, male_probability AS MaleProbability,
                   combi_rank AS CombiRank, combi_duplicate_priority AS CombiDuplicatePriority,
                   ignore_combi AS IgnoreCombi, price AS Price, best_work_suitability_label AS BestWorkSuitabilityLabel,
                   food_gauge_filled AS FoodGaugeFilled, food_gauge_empty AS FoodGaugeEmpty,
                   food_gauge_icon_url AS FoodGaugeIconUrl
            FROM tools_palworld.pal
            ORDER BY paldex_index, paldex_suffix
            """);

        return pals
            .Select(row => new PalListItemView(
                row.Id, row.Tribe, row.PaldexIndex, row.PaldexSuffix, row.Name, row.ImageUrl, row.Description,
                row.Rarity, row.Size, row.BaseHp, row.BaseAttack, row.BaseDefense, row.BaseWorkSpeed, row.BaseSupport,
                row.FoodAmount, row.RunSpeed, row.RideSprintSpeed, row.CaptureRateCorrect, row.MaleProbability,
                row.CombiRank, row.CombiDuplicatePriority, row.IgnoreCombi, row.Price, row.BestWorkSuitabilityLabel,
                row.FoodGaugeFilled, row.FoodGaugeEmpty, row.FoodGaugeIconUrl,
                elements.GetValueOrDefault(row.Id) ?? [],
                workSuitabilities.GetValueOrDefault(row.Id) ?? [],
                passiveSkills.GetValueOrDefault(row.Id) ?? [],
                activeSkills.GetValueOrDefault(row.Id) ?? [],
                partnerSkills.GetValueOrDefault(row.Id),
                drops.GetValueOrDefault(row.Id) ?? []))
            .ToList();
    }

    private sealed class ElementRow
    {
        public long PalId { get; set; }
        public long Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? IconUrl { get; set; }
    }

    private sealed class WorkSuitabilityRow
    {
        public long PalId { get; set; }
        public long Id { get; set; }
        public string Slug { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? IconUrl { get; set; }
        public int Level { get; set; }
        public int? MaxLevel { get; set; }
        public int? StarSegments { get; set; }
        public int? EmptySegments { get; set; }
        public bool IsPriority { get; set; }
    }

    private sealed class PassiveSkillRow
    {
        public long PalId { get; set; }
        public long Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Tooltip { get; set; }
        public string? RankIconUrl { get; set; }
    }

    private sealed class ActiveSkillRow
    {
        public long PalId { get; set; }
        public int UnlockLevel { get; set; }
        public long SkillId { get; set; }
        public string SkillSlug { get; set; } = string.Empty;
        public string SkillCategory { get; set; } = string.Empty;
        public string SkillName { get; set; } = string.Empty;
        public string? SkillIconUrl { get; set; }
        public decimal? SkillCooldown { get; set; }
        public int? SkillPower { get; set; }
        public string? SkillStatusEffect { get; set; }
        public string? SkillDescription { get; set; }
        public long? ElementId { get; set; }
        public string? ElementName { get; set; }
        public string? ElementIconUrl { get; set; }
    }

    private sealed class PartnerSkillRankRow
    {
        public long PalId { get; set; }
        public int SortOrder { get; set; }
        public string LevelLabel { get; set; } = string.Empty;
        public string Detail { get; set; } = string.Empty;
    }

    private sealed class PartnerSkillRow
    {
        public long PalId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? IconUrl { get; set; }
    }

    private sealed class DropRow
    {
        public long PalId { get; set; }
        public long ItemId { get; set; }
        public string ItemSlug { get; set; } = string.Empty;
        public string ItemName { get; set; } = string.Empty;
        public string? ItemIconUrl { get; set; }
        public int? QuantityMin { get; set; }
        public int? QuantityMax { get; set; }
        public decimal? ProbabilityPercent { get; set; }
        public string? LevelLabel { get; set; }
    }

    private sealed class PalRow
    {
        public long Id { get; set; }
        public string Tribe { get; set; } = string.Empty;
        public int? PaldexIndex { get; set; }
        public string? PaldexSuffix { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
        public string? Description { get; set; }
        public int? Rarity { get; set; }
        public string? Size { get; set; }
        public int? BaseHp { get; set; }
        public int? BaseAttack { get; set; }
        public int? BaseDefense { get; set; }
        public int? BaseWorkSpeed { get; set; }
        public int? BaseSupport { get; set; }
        public int? FoodAmount { get; set; }
        public int? RunSpeed { get; set; }
        public int? RideSprintSpeed { get; set; }
        public decimal? CaptureRateCorrect { get; set; }
        public decimal? MaleProbability { get; set; }
        public int? CombiRank { get; set; }
        public int? CombiDuplicatePriority { get; set; }
        public bool IgnoreCombi { get; set; }
        public int? Price { get; set; }
        public string? BestWorkSuitabilityLabel { get; set; }
        public int? FoodGaugeFilled { get; set; }
        public int? FoodGaugeEmpty { get; set; }
        public string? FoodGaugeIconUrl { get; set; }
    }
}

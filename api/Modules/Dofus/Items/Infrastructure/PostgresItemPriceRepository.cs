using Dapper;
using Npgsql;
using Tools.Api.Modules.Core.Common.Infrastructure;
using Tools.Api.Modules.Dofus.Items.Application.Ports;
using Tools.Api.Modules.Dofus.Items.Application.Views;

namespace Tools.Api.Modules.Dofus.Items.Infrastructure;

// Requête de lecture reprise telle quelle de l'API Java : mêmes prix, même ordre de lignes.
public sealed class PostgresItemPriceRepository(NpgsqlDataSource dataSource, PostgresSession session) : IItemPriceRepository
{
    // Prix communautaire : moyenne des prix de ce nombre de jours, à défaut le plus récent (un compte qui
    // n'envoie plus de prix tirait la moyenne vers des valeurs périmées pour toujours).
    private const int CommunityPriceWindowDays = 90;

    public async Task<List<ItemPriceView>> FindPrices(IReadOnlyCollection<long> itemIds, long userId, int gameServerId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var rows = await connection.QueryAsync<PriceRow>(new CommandDefinition(
            """
            SELECT
                i.id AS ItemId,
                parent.parent_item_ids AS ParentItemIds,

                /* =========================
                PRIX DIRECTS
                ========================= */

                COALESCE(up.price, 0)::bigint AS UserPrice,
                COALESCE(cp.avg_price, 0)::bigint AS CommunityAveragePrice,
                COALESCE(lp.price, 0)::bigint AS LastUpdatedPrice,

                /* =========================
                CRAFT — USER
                (craft enfant si existe, sinon PU)
                ========================= */

                CASE WHEN has_recipe THEN COALESCE(cu.price, 0)::bigint ELSE 0 END AS CraftUserPrice,

                /* =========================
                CRAFT — COMMU
                ========================= */

                CASE WHEN has_recipe THEN COALESCE(cc.price, 0)::bigint ELSE 0 END AS CraftCommunityPrice,

                /* =========================
                CRAFT — DERNIER
                ========================= */

                CASE WHEN has_recipe THEN COALESCE(cl.price, 0)::bigint ELSE 0 END AS CraftLastPrice,

                /* =========================
                CRAFT — BEST
                (PU ou craft, peu importe la source)
                ========================= */

                CASE WHEN has_recipe THEN COALESCE(cbest.price, 0)::bigint ELSE 0 END AS CraftCalculatedPrice,

                /* =========================
                CREATED AT
                ========================= */

                up.created_at AS UserPriceCreatedAt,
                cp.created_at AS CommunityAveragePriceCreatedAt,
                lp.created_at AS LastUpdatedPriceCreatedAt

            FROM tools_dofus.item i

            /* =========================
            PARENTS
            ========================= */

            LEFT JOIN LATERAL (
                SELECT ARRAY_AGG(r.item_id) AS parent_item_ids
                FROM tools_dofus.recipe r
                WHERE r.ingredient_id = i.id
            ) parent ON TRUE

            /* =========================
            HAS RECIPE
            ========================= */

            LEFT JOIN LATERAL (
                SELECT EXISTS (
                    SELECT 1
                    FROM tools_dofus.recipe r
                    WHERE r.item_id = i.id
                ) AS has_recipe
            ) rflag ON TRUE

            /* =========================
            PU USER
            ========================= */

            LEFT JOIN LATERAL (
                SELECT price, created_at
                FROM tools_dofus.item_price_user
                WHERE item_id = i.id
                AND user_id = @UserId
                AND game_server_id = @ServerId
                ORDER BY created_at DESC
                LIMIT 1
            ) up ON TRUE

            /* =========================
            PU COMMU
            ========================= */

            LEFT JOIN LATERAL (
                SELECT COALESCE(
                    AVG(NULLIF(price, 0)) FILTER (WHERE created_at >= LOCALTIMESTAMP - make_interval(days => @CommunityWindowDays)),
                    (ARRAY_AGG(price ORDER BY created_at DESC) FILTER (WHERE price > 0))[1]
                ) AS avg_price,
                COALESCE(MAX(created_at) FILTER (WHERE price > 0), MAX(created_at)) AS created_at
                FROM tools_dofus.item_price_user
                WHERE item_id = i.id
                AND game_server_id = @ServerId
            ) cp ON TRUE

            /* =========================
            PU LAST
            ========================= */

            LEFT JOIN LATERAL (
                SELECT price, created_at
                FROM tools_dofus.item_price_user
                WHERE item_id = i.id
                AND game_server_id = @ServerId
                ORDER BY created_at DESC, id DESC
                LIMIT 1
            ) lp ON TRUE

            /* =========================
            CRAFT USER (PU ou craft enfant)
            ========================= */

            LEFT JOIN LATERAL (
                SELECT SUM(
                    r.quantity * COALESCE(
                        lvl2.price,
                        lvl1.price,
                        pu.price,
                        0
                    )
                ) AS price
                FROM tools_dofus.recipe r

                /* craft niveau 1 */
                LEFT JOIN LATERAL (
                    SELECT SUM(rr.quantity * p.price) AS price
                    FROM tools_dofus.recipe rr
                    LEFT JOIN LATERAL (
                        SELECT price
                        FROM tools_dofus.item_price_user
                        WHERE item_id = rr.ingredient_id
                        AND user_id = @UserId
                        AND game_server_id = @ServerId
                        ORDER BY created_at DESC
                        LIMIT 1
                    ) p ON TRUE
                    WHERE rr.item_id = r.ingredient_id
                ) lvl1 ON TRUE

                /* craft niveau 2 */
                LEFT JOIN LATERAL (
                    SELECT SUM(rr2.quantity * p2.price) AS price
                    FROM tools_dofus.recipe rr1
                    JOIN tools_dofus.recipe rr2 ON rr2.item_id = rr1.ingredient_id
                    LEFT JOIN LATERAL (
                        SELECT price
                        FROM tools_dofus.item_price_user
                        WHERE item_id = rr2.ingredient_id
                        AND user_id = @UserId
                        AND game_server_id = @ServerId
                        ORDER BY created_at DESC
                        LIMIT 1
                    ) p2 ON TRUE
                    WHERE rr1.item_id = r.ingredient_id
                ) lvl2 ON TRUE

                /* PU fallback */
                LEFT JOIN LATERAL (
                    SELECT price
                    FROM tools_dofus.item_price_user
                    WHERE item_id = r.ingredient_id
                    AND user_id = @UserId
                    AND game_server_id = @ServerId
                    ORDER BY created_at DESC
                    LIMIT 1
                ) pu ON TRUE

                WHERE r.item_id = i.id
            ) cu ON TRUE

            /* =========================
            CRAFT COMMU
            ========================= */

            LEFT JOIN LATERAL (
                SELECT SUM(
                    r.quantity * COALESCE(
                        lvl2.price,
                        lvl1.price,
                        pu.avg_price,
                        0
                    )
                ) AS price
                FROM tools_dofus.recipe r

                LEFT JOIN LATERAL (
                    SELECT SUM(rr.quantity * p.avg_price) AS price
                    FROM tools_dofus.recipe rr
                    LEFT JOIN LATERAL (
                        SELECT COALESCE(
                            AVG(NULLIF(price, 0)) FILTER (WHERE created_at >= LOCALTIMESTAMP - make_interval(days => @CommunityWindowDays)),
                            (ARRAY_AGG(price ORDER BY created_at DESC) FILTER (WHERE price > 0))[1]
                        ) AS avg_price
                        FROM tools_dofus.item_price_user
                        WHERE item_id = rr.ingredient_id
                        AND game_server_id = @ServerId
                    ) p ON TRUE
                    WHERE rr.item_id = r.ingredient_id
                ) lvl1 ON TRUE

                LEFT JOIN LATERAL (
                    SELECT SUM(rr2.quantity * p2.avg_price) AS price
                    FROM tools_dofus.recipe rr1
                    JOIN tools_dofus.recipe rr2 ON rr2.item_id = rr1.ingredient_id
                    LEFT JOIN LATERAL (
                        SELECT COALESCE(
                            AVG(NULLIF(price, 0)) FILTER (WHERE created_at >= LOCALTIMESTAMP - make_interval(days => @CommunityWindowDays)),
                            (ARRAY_AGG(price ORDER BY created_at DESC) FILTER (WHERE price > 0))[1]
                        ) AS avg_price
                        FROM tools_dofus.item_price_user
                        WHERE item_id = rr2.ingredient_id
                        AND game_server_id = @ServerId
                    ) p2 ON TRUE
                    WHERE rr1.item_id = r.ingredient_id
                ) lvl2 ON TRUE

                LEFT JOIN LATERAL (
                    SELECT COALESCE(
                        AVG(NULLIF(price, 0)) FILTER (WHERE created_at >= LOCALTIMESTAMP - make_interval(days => @CommunityWindowDays)),
                        (ARRAY_AGG(price ORDER BY created_at DESC) FILTER (WHERE price > 0))[1]
                    ) AS avg_price
                    FROM tools_dofus.item_price_user
                    WHERE item_id = r.ingredient_id
                    AND game_server_id = @ServerId
                ) pu ON TRUE

                WHERE r.item_id = i.id
            ) cc ON TRUE

            /* =========================
            CRAFT LAST
            ========================= */

            LEFT JOIN LATERAL (
                SELECT SUM(
                    r.quantity * COALESCE(
                        lvl2.price,
                        lvl1.price,
                        pu.price,
                        0
                    )
                ) AS price
                FROM tools_dofus.recipe r

                LEFT JOIN LATERAL (
                    SELECT SUM(rr.quantity * p.price) AS price
                    FROM tools_dofus.recipe rr
                    LEFT JOIN LATERAL (
                        SELECT price
                        FROM tools_dofus.item_price_user
                        WHERE item_id = rr.ingredient_id
                        AND game_server_id = @ServerId
                        ORDER BY created_at DESC, id DESC
                        LIMIT 1
                    ) p ON TRUE
                    WHERE rr.item_id = r.ingredient_id
                ) lvl1 ON TRUE

                LEFT JOIN LATERAL (
                    SELECT SUM(rr2.quantity * p2.price) AS price
                    FROM tools_dofus.recipe rr1
                    JOIN tools_dofus.recipe rr2 ON rr2.item_id = rr1.ingredient_id
                    LEFT JOIN LATERAL (
                        SELECT price
                        FROM tools_dofus.item_price_user
                        WHERE item_id = rr2.ingredient_id
                        AND game_server_id = @ServerId
                        ORDER BY created_at DESC, id DESC
                        LIMIT 1
                    ) p2 ON TRUE
                    WHERE rr1.item_id = r.ingredient_id
                ) lvl2 ON TRUE

                LEFT JOIN LATERAL (
                    SELECT price
                    FROM tools_dofus.item_price_user
                    WHERE item_id = r.ingredient_id
                    AND game_server_id = @ServerId
                    ORDER BY created_at DESC, id DESC
                    LIMIT 1
                ) pu ON TRUE

                WHERE r.item_id = i.id
            ) cl ON TRUE

            /* =========================
            CRAFT BEST (PU OU CRAFT, PEU IMPORTE)
            ========================= */

            LEFT JOIN LATERAL (
                SELECT SUM(
                    r.quantity * COALESCE(
                        lvl2.price,
                        lvl1.price,
                        pu.price,
                        0
                    )
                ) AS price
                FROM tools_dofus.recipe r

                LEFT JOIN LATERAL (
                    SELECT SUM(rr.quantity * p.price) AS price
                    FROM tools_dofus.recipe rr
                    LEFT JOIN LATERAL (
                        SELECT price
                        FROM tools_dofus.item_price_user
                        WHERE item_id = rr.ingredient_id
                        AND game_server_id = @ServerId
                        ORDER BY created_at DESC, id DESC
                        LIMIT 1
                    ) p ON TRUE
                    WHERE rr.item_id = r.ingredient_id
                ) lvl1 ON TRUE

                LEFT JOIN LATERAL (
                    SELECT SUM(rr2.quantity * p2.price) AS price
                    FROM tools_dofus.recipe rr1
                    JOIN tools_dofus.recipe rr2 ON rr2.item_id = rr1.ingredient_id
                    LEFT JOIN LATERAL (
                        SELECT price
                        FROM tools_dofus.item_price_user
                        WHERE item_id = rr2.ingredient_id
                        AND game_server_id = @ServerId
                        ORDER BY created_at DESC, id DESC
                        LIMIT 1
                    ) p2 ON TRUE
                    WHERE rr1.item_id = r.ingredient_id
                ) lvl2 ON TRUE

                LEFT JOIN LATERAL (
                    SELECT price
                    FROM tools_dofus.item_price_user
                    WHERE item_id = r.ingredient_id
                    AND game_server_id = @ServerId
                    ORDER BY created_at DESC, id DESC
                    LIMIT 1
                ) pu ON TRUE

                WHERE r.item_id = i.id
            ) cbest ON TRUE

            WHERE i.id = ANY(@ItemIds)
            """,
            new { ItemIds = itemIds.ToArray(), UserId = userId, ServerId = gameServerId, CommunityWindowDays = CommunityPriceWindowDays }));
        return rows.Select(row => new ItemPriceView(
            row.ItemId, row.ParentItemIds, row.UserPrice, row.CommunityAveragePrice, row.LastUpdatedPrice,
            row.CraftUserPrice, row.CraftCommunityPrice, row.CraftLastPrice, row.CraftCalculatedPrice,
            AsUtc(row.UserPriceCreatedAt), AsUtc(row.CommunityAveragePriceCreatedAt), AsUtc(row.LastUpdatedPriceCreatedAt))).ToList();
    }

    public async Task<int> CountExistingItems(IReadOnlyCollection<long> itemIds)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        return await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT COUNT(*) FROM tools_dofus.item WHERE id = ANY(@ItemIds)", new { ItemIds = itemIds.ToArray() }));
    }

    public async Task<long?> FindUserIdByEmail(string email)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        return await connection.QueryFirstOrDefaultAsync<long?>(new CommandDefinition(
            "SELECT id FROM tools_core.users WHERE lower(email) = lower(@Email)", new { Email = email }));
    }

    public Task Save(long itemId, int gameServerId, long userId, long price) =>
        Connection().ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO tools_dofus.item_price_user (item_id, game_server_id, user_id, price, created_at)
            VALUES (@ItemId, @ServerId, @UserId, @Price, NOW())
            ON CONFLICT (item_id, game_server_id, user_id)
            DO UPDATE SET price = EXCLUDED.price, created_at = NOW()
            """,
            new { ItemId = itemId, ServerId = gameServerId, UserId = (int)userId, Price = (double)price },
            session.Transaction));

    // created_at : timestamp sans fuseau rempli par NOW() sur une base en UTC.
    private static DateTime? AsUtc(DateTime? value) => value is null ? null : DateTime.SpecifyKind(value.Value, DateTimeKind.Utc);

    private NpgsqlConnection Connection() => session.Connection
        ?? throw new InvalidOperationException("Aucune transaction ouverte : cette écriture doit être encadrée.");

    // Propriétés plutôt que constructeur : Dapper ne fait pas correspondre une colonne tableau à un paramètre long[].
    private sealed class PriceRow
    {
        public long ItemId { get; init; }
        public long[]? ParentItemIds { get; init; }
        public long UserPrice { get; init; }
        public long CommunityAveragePrice { get; init; }
        public long LastUpdatedPrice { get; init; }
        public long CraftUserPrice { get; init; }
        public long CraftCommunityPrice { get; init; }
        public long CraftLastPrice { get; init; }
        public long CraftCalculatedPrice { get; init; }
        public DateTime? UserPriceCreatedAt { get; init; }
        public DateTime? CommunityAveragePriceCreatedAt { get; init; }
        public DateTime? LastUpdatedPriceCreatedAt { get; init; }
    }
}

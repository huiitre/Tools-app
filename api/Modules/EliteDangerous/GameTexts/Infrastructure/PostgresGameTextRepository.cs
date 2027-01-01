using Dapper;
using Npgsql;
using Tools.Api.Modules.EliteDangerous.GameTexts.Application.Ports;
using Tools.Api.Modules.EliteDangerous.GameTexts.Domain;

namespace Tools.Api.Modules.EliteDangerous.GameTexts.Infrastructure;

public sealed class PostgresGameTextRepository(NpgsqlDataSource dataSource) : IGameTextRepository
{
    public async Task<List<GameText>> List(string language)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var texts = await connection.QueryAsync<GameText>(
            """
            SELECT DISTINCT ON (t.key) t.key AS Key, t.text AS Text
            FROM tools_elite_dangerous.game_text t
            WHERE t.language IN (@Language, 'en')
              AND NOT EXISTS (SELECT 1 FROM tools_elite_dangerous.item i WHERE i.symbol = t.key)
              AND NOT EXISTS (SELECT 1 FROM tools_elite_dangerous.ship_module m WHERE m.text_key = t.key)
            ORDER BY t.key, t.language = @Language DESC
            """,
            new { Language = language });
        return texts.AsList();
    }

    public async Task<int> Learn(string language, IReadOnlyCollection<GameText> texts)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        return await connection.ExecuteAsync(
            """
            INSERT INTO tools_elite_dangerous.game_text AS t (key, language, text, origin)
            SELECT DISTINCT ON (seen.key) seen.key, @Language, seen.text, 'JOURNAL'
            FROM unnest(@Keys, @Texts) AS seen (key, text)
            WHERE starts_with(seen.key, 'codex_ent_')
               OR EXISTS (SELECT 1 FROM tools_elite_dangerous.item i WHERE i.symbol = seen.key)
               OR EXISTS (SELECT 1 FROM tools_elite_dangerous.ship_module m WHERE m.text_key = seen.key)
               OR seen.key IN (SELECT unnest(journal_codes) FROM tools_elite_dangerous.recipe)
            ON CONFLICT (key, language) DO UPDATE SET text = excluded.text, origin = excluded.origin
            WHERE t.origin = 'MANUAL'
            """,
            new { Language = language, Keys = texts.Select(entry => entry.Key).ToArray(), Texts = texts.Select(entry => entry.Text).ToArray() });
    }
}

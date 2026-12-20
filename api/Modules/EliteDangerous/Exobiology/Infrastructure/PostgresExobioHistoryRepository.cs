using System.Data;
using Dapper;
using Npgsql;
using Tools.Api.Modules.EliteDangerous.Exobiology.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Exobiology.Application.Views;
using Tools.Api.Modules.EliteDangerous.Exobiology.Domain;

namespace Tools.Api.Modules.EliteDangerous.Exobiology.Infrastructure;

// Adaptateur PostgreSQL/Dapper du port IExobioHistoryRepository. Un lot est écrit dans une transaction ; une ligne
// déjà présente (même clé unique) est ignorée, pour que Tools puisse renvoyer tout l'historique sans doublon.
public sealed class PostgresExobioHistoryRepository(NpgsqlDataSource dataSource) : IExobioHistoryRepository
{
    // Le commandant est rattaché à l'utilisateur : un FID déjà vu garde sa ligne, seul son nom est remplacé.
    private const string UpsertCommanderSql = """
        INSERT INTO tools_elite_dangerous.commander (user_id, fid, name)
        VALUES (@UserId, @Fid, @Name)
        ON CONFLICT ON CONSTRAINT uq_elite_commander_user_fid
            DO UPDATE SET name = EXCLUDED.name, updated_at = now()
            WHERE tools_elite_dangerous.commander.name <> EXCLUDED.name
        RETURNING id
        """;

    private const string FindCommanderSql = """
        SELECT id FROM tools_elite_dangerous.commander WHERE user_id = @UserId AND fid = @Fid
        """;

    private const string InsertSampleSql = """
        INSERT INTO tools_elite_dangerous.exobio_sample
            (commander_id, sampled_at, scan_type, genus_symbol, species_symbol, species_name, variant_symbol,
             variant_name, system_address, system_name, body_id, body_name, expected_value, bonus_expected)
        VALUES (@CommanderId, @SampledAt, @ScanType, @GenusSymbol, @SpeciesSymbol, @SpeciesName, @VariantSymbol,
                @VariantName, @SystemAddress, @SystemName, @BodyId, @BodyName, @ExpectedValue, @BonusExpected)
        ON CONFLICT ON CONSTRAINT uq_elite_exobio_sample DO NOTHING
        """;

    private const string InsertSaleSql = """
        INSERT INTO tools_elite_dangerous.exobio_sale
            (commander_id, sold_at, market_id, station_name, line_index, genus_symbol, species_symbol, species_name,
             variant_symbol, variant_name, value, bonus)
        VALUES (@CommanderId, @SoldAt, @MarketId, @StationName, @LineIndex, @GenusSymbol, @SpeciesSymbol, @SpeciesName,
                @VariantSymbol, @VariantName, @Value, @Bonus)
        ON CONFLICT ON CONSTRAINT uq_elite_exobio_sale DO NOTHING
        """;

    private const string InsertDeathSql = """
        INSERT INTO tools_elite_dangerous.exobio_death (commander_id, died_at, lost_count, lost_expected_value)
        VALUES (@CommanderId, @DiedAt, @LostCount, @LostExpectedValue)
        ON CONFLICT ON CONSTRAINT uq_elite_exobio_death DO NOTHING
        """;

    public Task<int> SaveSamples(long userId, Commander commander, IReadOnlyList<ExobioSample> samples) =>
        InsertAll(userId, commander, InsertSampleSql, commanderId => samples.Select(sample => new
        {
            CommanderId = commanderId,
            sample.SampledAt,
            sample.ScanType,
            sample.Species.GenusSymbol,
            sample.Species.SpeciesSymbol,
            sample.Species.SpeciesName,
            sample.Species.VariantSymbol,
            sample.Species.VariantName,
            sample.SystemAddress,
            sample.SystemName,
            sample.BodyId,
            sample.BodyName,
            sample.ExpectedValue,
            sample.BonusExpected,
        }));

    public Task<int> SaveSales(long userId, Commander commander, IReadOnlyList<ExobioSale> sales) =>
        InsertAll(userId, commander, InsertSaleSql, commanderId => sales.Select(sale => new
        {
            CommanderId = commanderId,
            sale.SoldAt,
            sale.MarketId,
            sale.StationName,
            sale.LineIndex,
            sale.Species.GenusSymbol,
            sale.Species.SpeciesSymbol,
            sale.Species.SpeciesName,
            sale.Species.VariantSymbol,
            sale.Species.VariantName,
            sale.Value,
            sale.Bonus,
        }));

    public Task<int> SaveDeaths(long userId, Commander commander, IReadOnlyList<ExobioDeath> deaths) =>
        InsertAll(userId, commander, InsertDeathSql, commanderId => deaths.Select(death => new
        {
            CommanderId = commanderId,
            death.DiedAt,
            death.LostCount,
            death.LostExpectedValue,
        }));

    public async Task<ExobioHistoryView> FindHistory(long userId, DateTime from, DateTime to)
    {
        const string samplesSql = """
            SELECT s.sampled_at AS SampledAt, s.scan_type AS ScanType, c.name AS CommanderName, s.species_name AS SpeciesName,
                   s.variant_name AS VariantName, s.system_name AS SystemName, s.body_name AS BodyName,
                   s.expected_value AS ExpectedValue, s.bonus_expected AS BonusExpected
            FROM tools_elite_dangerous.exobio_sample s
            JOIN tools_elite_dangerous.commander c ON c.id = s.commander_id
            WHERE c.user_id = @UserId AND s.sampled_at >= @From AND s.sampled_at < @To
            ORDER BY s.sampled_at
            """;

        // Une vente du jeu = toutes les lignes d'un même commandant, au même instant, à la même station.
        const string salesSql = """
            SELECT v.sold_at AS SoldAt, c.name AS CommanderName, MAX(v.station_name) AS StationName,
                   COUNT(*)::int AS SpeciesCount, SUM(v.value + v.bonus)::bigint AS Total
            FROM tools_elite_dangerous.exobio_sale v
            JOIN tools_elite_dangerous.commander c ON c.id = v.commander_id
            WHERE c.user_id = @UserId AND v.sold_at >= @From AND v.sold_at < @To
            GROUP BY v.commander_id, c.name, v.sold_at, v.market_id
            ORDER BY v.sold_at
            """;

        const string deathsSql = """
            SELECT d.died_at AS DiedAt, c.name AS CommanderName, d.lost_count AS LostCount,
                   d.lost_expected_value AS LostExpectedValue
            FROM tools_elite_dangerous.exobio_death d
            JOIN tools_elite_dangerous.commander c ON c.id = d.commander_id
            WHERE c.user_id = @UserId AND d.died_at >= @From AND d.died_at < @To
            ORDER BY d.died_at
            """;

        var parameters = new { UserId = userId, From = from, To = to };
        await using var connection = await dataSource.OpenConnectionAsync();
        var samples = await connection.QueryAsync<ExobioSampleView>(new CommandDefinition(samplesSql, parameters));
        var sales = await connection.QueryAsync<ExobioSaleView>(new CommandDefinition(salesSql, parameters));
        var deaths = await connection.QueryAsync<ExobioDeathView>(new CommandDefinition(deathsSql, parameters));

        return new ExobioHistoryView(samples.ToList(), sales.ToList(), deaths.ToList());
    }

    // Dapper rejoue la requête pour chaque ligne ; le total compte seulement les lignes réellement ajoutées.
    private async Task<int> InsertAll(long userId, Commander commander, string sql, Func<long, IEnumerable<object>> rows)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        var commanderId = await SaveCommander(connection, transaction, userId, commander);
        var inserted = await connection.ExecuteAsync(new CommandDefinition(sql, rows(commanderId).ToList(), transaction));
        await transaction.CommitAsync();

        return inserted;
    }

    // Nom inchangé : l'upsert ne renvoie rien (aucune écriture inutile), la ligne existante est relue.
    private static async Task<long> SaveCommander(IDbConnection connection, IDbTransaction transaction, long userId, Commander commander)
    {
        var parameters = new { UserId = userId, commander.Fid, commander.Name };
        return await connection.ExecuteScalarAsync<long?>(new CommandDefinition(UpsertCommanderSql, parameters, transaction))
            ?? await connection.ExecuteScalarAsync<long>(new CommandDefinition(FindCommanderSql, parameters, transaction));
    }
}

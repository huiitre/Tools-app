using System.Text.Json;
using Dapper;
using Npgsql;
using Tools.Api.Modules.Dofus.Almanax.Application.Ports;
using Tools.Api.Modules.Dofus.Almanax.Domain;
using Tools.Api.Modules.Dofus.Items.Application.Views;
using Tools.Api.Modules.Dofus.Items.Infrastructure;

namespace Tools.Api.Modules.Dofus.Almanax.Infrastructure;

public sealed class PostgresAlmanaxReader(NpgsqlDataSource dataSource, ItemDetailsLoader itemDetailsLoader) : IAlmanaxReader
{
    private const string Dofus3 = "dofus3";

    // Ordre physique de la table, celui que lisait l'API Java : il départage deux almanax à égalité.
    public async Task<List<AlmanaxEntry>> FindAll()
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var rows = await connection.QueryAsync<AlmanaxRow>(
            """
            SELECT id, name, description, dates::text AS Dates, COALESCE(item_id, 0) AS ItemId, COALESCE(item_quantity, 0)::bigint AS ItemQuantity
            FROM tools_dofus.almanax
            ORDER BY ctid
            """);
        return rows.Select(row => new AlmanaxEntry(
            row.Id,
            row.Name,
            AlmanaxCalendar.ParseDescription(row.Description),
            JsonSerializer.Deserialize<List<string>>(row.Dates) ?? [],
            row.ItemId,
            row.ItemQuantity)).ToList();
    }

    public async Task<bool> Exists(long almanaxId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        return await connection.ExecuteScalarAsync<bool>(new CommandDefinition(
            "SELECT EXISTS (SELECT 1 FROM tools_dofus.almanax WHERE id = @AlmanaxId)", new { AlmanaxId = almanaxId }));
    }

    public async Task<Dictionary<long, ItemView>> FindDofus3Items(IReadOnlyCollection<long> itemIds)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var rows = (await connection.QueryAsync<ItemRows.Row>(new CommandDefinition(
            $"""
            {ItemRows.Select}
            WHERE i.game_version_id = (SELECT id FROM tools_dofus.game_version WHERE code = @Code) AND i.id = ANY(@ItemIds)
            """,
            new { Code = Dofus3, ItemIds = itemIds.ToArray() }))).ToList();

        var images = await itemDetailsLoader.LoadImages(connection, itemIds, Dofus3);
        var farmZones = await itemDetailsLoader.LoadFarmZones(connection, itemIds, Dofus3);
        return rows.ToDictionary(row => row.Id, row => ItemRows.ToView(row, images[row.Id].ToList(), null, farmZones.GetValueOrDefault(row.Id) ?? []));
    }

    private sealed record AlmanaxRow(long Id, string Name, string Description, string Dates, long ItemId, long ItemQuantity);
}

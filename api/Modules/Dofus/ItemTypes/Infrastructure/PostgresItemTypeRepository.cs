using Dapper;
using Npgsql;
using Tools.Api.Modules.Dofus.ItemTypes.Application.Ports;
using Tools.Api.Modules.Dofus.ItemTypes.Application.Views;

namespace Tools.Api.Modules.Dofus.ItemTypes.Infrastructure;

// Référentiel en lecture seule : chaque requête ouvre sa propre connexion.
public sealed class PostgresItemTypeRepository(NpgsqlDataSource dataSource) : IItemTypeRepository
{
    public async Task<List<ItemTypeView>> FindAllByGameVersionId(int gameVersionId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();

        var itemTypes = await connection.QueryAsync<ItemTypeView>(new CommandDefinition(
            """
            SELECT id AS Id, asset_id AS AssetId, game_version_id AS GameVersionId, name AS Name
            FROM tools_dofus.item_type
            WHERE game_version_id = @GameVersionId
            ORDER BY id
            """,
            new { GameVersionId = gameVersionId }));

        return itemTypes.ToList();
    }
}

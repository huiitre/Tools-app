using Dapper;
using Npgsql;
using Tools.Api.Modules.Dofus.Breeds.Application.Ports;
using Tools.Api.Modules.Dofus.Breeds.Application.Views;
using Tools.Api.Modules.Dofus.Breeds.Domain;
using Tools.Api.Modules.Dofus.Common.Infrastructure;

namespace Tools.Api.Modules.Dofus.Breeds.Infrastructure;

// Référentiel en lecture seule : chaque requête ouvre sa propre connexion.
public sealed class PostgresBreedRepository(
    NpgsqlDataSource dataSource,
    DofusAssetUrlBuilder assetUrlBuilder) : IBreedRepository
{
    public async Task<List<BreedView>> FindAllByGameVersionId(int gameVersionId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();

        var breeds = await connection.QueryAsync<BreedRow>(new CommandDefinition(
            "SELECT id AS Id, asset_id AS AssetId, name AS Name FROM tools_dofus.breed WHERE game_version_id = @GameVersionId",
            new { GameVersionId = (long)gameVersionId }));

        var heads = (await connection.QueryAsync<HeadRow>(new CommandDefinition(
            """
            SELECT bi.breed_id AS BreedId, bi.sex AS Sex, bi.icon_id AS IconId
            FROM tools_dofus.breed_image bi
            JOIN tools_dofus.breed b ON b.id = bi.breed_id
            WHERE b.game_version_id = @GameVersionId
            """,
            new { GameVersionId = (long)gameVersionId }))).ToDictionary(head => (head.BreedId, head.Sex));

        // Tri ordinal, comme String.compareTo côté Java.
        return breeds
            .OrderBy(breed => breed.Name, StringComparer.Ordinal)
            .Select(breed =>
            {
                var sex = BreedSexes.DisplayedSexOf(breed.AssetId).ToString().ToUpperInvariant();
                var iconUrl = heads.TryGetValue((breed.Id, sex), out var head)
                    ? assetUrlBuilder.Icon("class_head", $"Head_{head.IconId}")
                    : null;
                return new BreedView(breed.Id, breed.Name, iconUrl);
            })
            .ToList();
    }

    private sealed record BreedRow(long Id, long AssetId, string Name);

    // Sex : MALE ou FEMALE, tel qu'en base.
    private sealed record HeadRow(long BreedId, string Sex, int IconId);
}

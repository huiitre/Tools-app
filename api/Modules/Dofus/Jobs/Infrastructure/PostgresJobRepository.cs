using Dapper;
using Npgsql;
using Tools.Api.Modules.Dofus.Common.Infrastructure;
using Tools.Api.Modules.Dofus.Jobs.Application.Ports;
using Tools.Api.Modules.Dofus.Jobs.Application.Views;

namespace Tools.Api.Modules.Dofus.Jobs.Infrastructure;

// Référentiel en lecture seule : chaque requête ouvre sa propre connexion.
public sealed class PostgresJobRepository(
    NpgsqlDataSource dataSource,
    DofusAssetUrlBuilder assetUrlBuilder) : IJobRepository
{
    public async Task<List<JobView>> FindAllByGameVersionId(int gameVersionId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();

        var jobs = await connection.QueryAsync<JobRow>(new CommandDefinition(
            "SELECT id AS Id, name AS Name, icon_id AS IconId FROM tools_dofus.job WHERE game_version_id = @GameVersionId",
            new { GameVersionId = (long)gameVersionId }));

        // Tri ordinal, comme String.compareTo côté Java.
        return jobs
            .OrderBy(job => job.Name, StringComparer.Ordinal)
            .Select(job => new JobView(
                job.Id,
                job.Name,
                job.IconId is null ? null : assetUrlBuilder.Icon("job", job.IconId.Value.ToString())))
            .ToList();
    }

    private sealed record JobRow(long Id, string Name, int? IconId);
}

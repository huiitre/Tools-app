using Dapper;
using Npgsql;
using Tools.Api.Modules.Palworld.Breeding.Application.Ports;
using Tools.Api.Modules.Palworld.Breeding.Domain;

namespace Tools.Api.Modules.Palworld.Breeding.Infrastructure;

public sealed class PostgresBreedingCatalogRepository(NpgsqlDataSource dataSource) : IBreedingCatalogRepository
{
    public async Task<List<BreedingPal>> FindAllPals()
    {
        const string sql = """
            SELECT id AS Id, tribe AS Tribe, name AS Name, combi_rank AS CombiRank,
                   combi_duplicate_priority AS CombiDuplicatePriority, ignore_combi AS IgnoreCombi
            FROM tools_palworld.pal
            """;

        await using var connection = await dataSource.OpenConnectionAsync();
        var rows = await connection.QueryAsync<PalRow>(new CommandDefinition(sql));

        return rows
            .Select(row => new BreedingPal(row.Id, row.Tribe, row.Name, row.CombiRank, row.CombiDuplicatePriority, row.IgnoreCombi))
            .ToList();
    }

    public async Task<List<BreedingExceptionEntry>> FindAllExceptions()
    {
        const string sql = """
            SELECT parent_a_pal_id AS ParentAPalId, parent_a_gender AS ParentAGender,
                   parent_b_pal_id AS ParentBPalId, parent_b_gender AS ParentBGender, child_pal_id AS ChildPalId
            FROM tools_palworld.breeding_exception
            """;

        await using var connection = await dataSource.OpenConnectionAsync();
        var rows = await connection.QueryAsync<ExceptionRow>(new CommandDefinition(sql));

        return rows
            .Select(row => new BreedingExceptionEntry(
                row.ParentAPalId, GenderCodes.FromCode(row.ParentAGender),
                row.ParentBPalId, GenderCodes.FromCode(row.ParentBGender),
                row.ChildPalId))
            .ToList();
    }

    private sealed class PalRow
    {
        public long Id { get; set; }
        public string Tribe { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int? CombiRank { get; set; }
        public int? CombiDuplicatePriority { get; set; }
        public bool IgnoreCombi { get; set; }
    }

    private sealed class ExceptionRow
    {
        public long ParentAPalId { get; set; }
        public string? ParentAGender { get; set; }
        public long ParentBPalId { get; set; }
        public string? ParentBGender { get; set; }
        public long ChildPalId { get; set; }
    }
}

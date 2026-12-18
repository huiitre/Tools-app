namespace Tools.Api.Modules.Bourse.Imports.Application.Ports;

public sealed record ImportRecord(
    long Id,
    DateTimeOffset ImportedAt,
    DateOnly PeriodFrom,
    DateOnly PeriodTo,
    int LinesRead,
    int LinesAdded);

// Appelé après vérification que le compte appartient à l'appelant.
public interface IImportRepository
{
    Task<List<ImportRecord>> FindAllByAccountId(long accountId);
    Task<long> Create(long accountId, DateOnly periodFrom, DateOnly periodTo, int linesRead, int linesAdded);
}

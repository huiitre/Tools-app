using Tools.Api.Modules.EliteDangerous.SpanshImports.Domain;

namespace Tools.Api.Modules.EliteDangerous.SpanshImports.Application.Ports;

public interface ISpanshImportRepository
{
    Task<SpanshImport> Add(DateTime startedAt, long startedBy, int maxAgeDays);

    Task SaveResult(SpanshImport import);

    Task<SpanshImport?> FindLatest();
}

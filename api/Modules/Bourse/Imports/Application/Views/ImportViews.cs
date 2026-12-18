using Tools.Api.Modules.Bourse.Imports.Application.Ports;

namespace Tools.Api.Modules.Bourse.Imports.Application.Views;

public sealed record StatementLabelView(string Label, int Lines, long? InstrumentId, string? InstrumentName, string? Isin);

// Aperçu d'un relevé : rien n'est enregistré.
public sealed record ImportPreviewView(
    DateOnly PeriodFrom,
    DateOnly PeriodTo,
    int LinesRead,
    int LinesToAdd,
    int LinesAlreadyImported,
    List<StatementLabelView> Labels);

public sealed record ImportView(
    long Id,
    DateTimeOffset ImportedAt,
    DateOnly PeriodFrom,
    DateOnly PeriodTo,
    int LinesRead,
    int LinesAdded)
{
    public static ImportView From(ImportRecord record) => new(
        record.Id, record.ImportedAt, record.PeriodFrom, record.PeriodTo, record.LinesRead, record.LinesAdded);
}

public sealed record BrokerView(string Code, string Name);

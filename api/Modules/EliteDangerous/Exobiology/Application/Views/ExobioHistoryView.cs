namespace Tools.Api.Modules.EliteDangerous.Exobiology.Application.Views;

// Historique d'une période, tous commandants de l'utilisateur : prélèvements (montant attendu), ventes réelles, morts.
public sealed record ExobioHistoryView(
    List<ExobioSampleView> Samples,
    List<ExobioSaleView> Sales,
    List<ExobioDeathView> Deaths);

// Log, Sample ou Analyse ; seule l'analyse (3e prélèvement) rapporte.
public sealed record ExobioSampleView(
    DateTime SampledAt,
    string ScanType,
    string CommanderName,
    string SpeciesName,
    string VariantName,
    string? SystemName,
    string? BodyName,
    long ExpectedValue,
    bool BonusExpected);

// Une vente entière (toutes ses lignes), montants réels bonus compris.
public sealed record ExobioSaleView(
    DateTime SoldAt,
    string CommanderName,
    string? StationName,
    int SpeciesCount,
    long Total);

public sealed record ExobioDeathView(
    DateTime DiedAt,
    string CommanderName,
    int LostCount,
    long LostExpectedValue);

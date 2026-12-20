using Tools.Api.Modules.Core.Common.Application.Exceptions;

namespace Tools.Api.Modules.EliteDangerous.Exobiology.Domain;

// Un prélèvement (ScanOrganic) : Log, Sample ou Analyse, avec le montant attendu à la vente.
public sealed record ExobioSample(
    DateTime SampledAt,
    string ScanType,
    OrganicSpecies Species,
    long SystemAddress,
    string? SystemName,
    int BodyId,
    string? BodyName,
    long ExpectedValue,
    bool BonusExpected)
{
    private static readonly string[] ScanTypes = ["Log", "Sample", "Analyse"];

    public static ExobioSample Create(
        DateTime sampledAt, string scanType, OrganicSpecies species, long systemAddress,
        string? systemName, int bodyId, string? bodyName, long expectedValue, bool bonusExpected)
    {
        if (!ScanTypes.Contains(scanType)) throw AppException.Validation("EXOBIO_SCAN_TYPE_INVALID", $"Type de prélèvement inconnu : {scanType}.");
        if (expectedValue < 0) throw AppException.Validation("EXOBIO_AMOUNT_INVALID", "Le montant attendu ne peut pas être négatif.");

        return new ExobioSample(sampledAt, scanType, species, systemAddress, systemName, bodyId, bodyName, expectedValue, bonusExpected);
    }
}

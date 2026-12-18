namespace Tools.Api.Modules.Bourse.Contributions.Application.Ports;

public sealed record StoredMonthlyContribution(long InstrumentId, string EncryptedAmount, string EncryptionIv);

// Versements mensuels prévus par chaque utilisateur, montants chiffrés.
public interface IMonthlyContributionRepository
{
    Task<List<StoredMonthlyContribution>> FindByUserId(long userId);
    Task ReplaceAll(long userId, IReadOnlyList<StoredMonthlyContribution> contributions);
    Task DeleteByInstrument(long userId, long instrumentId);
}

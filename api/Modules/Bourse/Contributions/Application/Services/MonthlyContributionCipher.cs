using System.Globalization;
using Tools.Api.Modules.Bourse.Contributions.Application.Ports;
using Tools.Api.Modules.Bourse.Contributions.Domain;
using Tools.Api.Modules.Core.Common.Application.Ports;

namespace Tools.Api.Modules.Bourse.Contributions.Application.Services;

// Le montant d'un versement mensuel est chiffré avec un IV propre à chaque ligne.
public sealed class MonthlyContributionCipher(ITextCipher cipher)
{
    public StoredMonthlyContribution Encrypt(MonthlyContribution contribution)
    {
        var iv = cipher.GenerateIv();
        return new StoredMonthlyContribution(contribution.InstrumentId,
            cipher.Encrypt(contribution.Amount.ToString(CultureInfo.InvariantCulture), iv), iv);
    }

    public MonthlyContribution Decrypt(StoredMonthlyContribution stored) =>
        new(stored.InstrumentId, decimal.Parse(cipher.Decrypt(stored.EncryptedAmount, stored.EncryptionIv), CultureInfo.InvariantCulture));
}

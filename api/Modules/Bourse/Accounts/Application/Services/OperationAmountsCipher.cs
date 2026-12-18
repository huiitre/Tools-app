using System.Text.Json;
using Tools.Api.Modules.Bourse.Accounts.Application.Ports;
using Tools.Api.Modules.Bourse.Accounts.Domain;
using Tools.Api.Modules.Core.Common.Application.Ports;

namespace Tools.Api.Modules.Bourse.Accounts.Application.Services;

// Les montants d'une opération sont chiffrés ensemble, en JSON, avec un IV propre à chaque ligne.
public sealed class OperationAmountsCipher(ITextCipher cipher)
{
    public (string EncryptedAmounts, string Iv) Encrypt(OperationAmounts amounts)
    {
        var iv = cipher.GenerateIv();
        return (cipher.Encrypt(JsonSerializer.Serialize(amounts), iv), iv);
    }

    public Operation Decrypt(StoredOperation stored)
    {
        var amounts = JsonSerializer.Deserialize<OperationAmounts>(cipher.Decrypt(stored.EncryptedAmounts, stored.EncryptionIv))
            ?? throw new InvalidOperationException($"Montants illisibles pour l'opération {stored.Id}.");

        return new Operation(stored.Id, stored.InstrumentId, stored.Type, stored.Date, amounts);
    }

    public string Fingerprint(string canonicalText) => cipher.Fingerprint(canonicalText);
}

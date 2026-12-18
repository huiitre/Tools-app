using Tools.Api.Modules.Bourse.Accounts.Domain;

namespace Tools.Api.Modules.Bourse.Accounts.Application.Ports;

// Opération telle qu'elle est stockée : montants chiffrés.
public sealed record StoredOperation(
    long Id,
    long InstrumentId,
    OperationType Type,
    DateOnly Date,
    string EncryptedAmounts,
    string EncryptionIv);

public sealed record NewOperation(
    long InstrumentId,
    OperationType Type,
    DateOnly Date,
    string EncryptedAmounts,
    string EncryptionIv,
    string Fingerprint);

// Appelé après vérification que le compte appartient à l'appelant.
public interface IOperationRepository
{
    Task<List<StoredOperation>> FindAllByAccountId(long accountId);
    Task<HashSet<string>> FindFingerprintsByAccountId(long accountId);
    Task CreateMany(long accountId, long importId, IReadOnlyList<NewOperation> operations);
}

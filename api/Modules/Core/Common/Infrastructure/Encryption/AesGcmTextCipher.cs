using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Tools.Api.Modules.Core.Common.Application.Ports;

namespace Tools.Api.Modules.Core.Common.Infrastructure.Encryption;

// AES-256-GCM, même format que le chiffrement des jetons Valorant : chiffré suivi du tag, en Base64.
// L'empreinte utilise une clé dérivée de la clé maître, jamais la clé maître elle-même.
public sealed class AesGcmTextCipher : ITextCipher
{
    private const int IvLengthInBytes = 12;
    private const int TagLengthInBytes = 16;

    private readonly byte[] masterKey;
    private readonly byte[] fingerprintKey;

    public AesGcmTextCipher(IOptions<EncryptionOptions> options)
    {
        var configuredKey = options.Value.MasterKey;

        if (string.IsNullOrWhiteSpace(configuredKey))
        {
            throw new InvalidOperationException(
                "Encryption:MasterKey (ou TOOLS_ENCRYPTION_KEY) n'est pas configurée : les données chiffrées ne peuvent être ni lues ni écrites.");
        }

        masterKey = Convert.FromBase64String(configuredKey);
        fingerprintKey = HKDF.DeriveKey(HashAlgorithmName.SHA256, masterKey, 32, info: "tools-fingerprint"u8.ToArray());
    }

    public string GenerateIv() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(IvLengthInBytes));

    public string Encrypt(string plainText, string iv)
    {
        var plainBytes = Encoding.UTF8.GetBytes(plainText);
        var cipherBytes = new byte[plainBytes.Length];
        var tag = new byte[TagLengthInBytes];

        using var aes = new AesGcm(masterKey, TagLengthInBytes);
        aes.Encrypt(Convert.FromBase64String(iv), plainBytes, cipherBytes, tag);

        return Convert.ToBase64String([.. cipherBytes, .. tag]);
    }

    public string Decrypt(string cipherText, string iv)
    {
        var payload = Convert.FromBase64String(cipherText);

        if (payload.Length < TagLengthInBytes)
        {
            throw new CryptographicException("Le chiffré est trop court pour porter son tag d'authentification.");
        }

        var cipherBytes = payload.AsSpan(0, payload.Length - TagLengthInBytes);
        var tag = payload.AsSpan(payload.Length - TagLengthInBytes);
        var plainBytes = new byte[cipherBytes.Length];

        using var aes = new AesGcm(masterKey, TagLengthInBytes);
        aes.Decrypt(Convert.FromBase64String(iv), cipherBytes, tag, plainBytes);

        return Encoding.UTF8.GetString(plainBytes);
    }

    public string Fingerprint(string text) =>
        Convert.ToHexStringLower(HMACSHA256.HashData(fingerprintKey, Encoding.UTF8.GetBytes(text)));
}

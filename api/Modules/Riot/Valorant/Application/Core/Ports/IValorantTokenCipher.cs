namespace Tools.Api.Modules.Riot.Valorant.Application.Core.Ports;

// Chiffrement du refresh token stocké en base (AES-GCM côté Java, colonnes `encrypted_refresh` et
// `encryption_iv`). Le Core a depuis un chiffrement transverse de même format (`ITextCipher`, utilisé
// par Bourse) ; Riot n'y est pas encore passé.
public interface IValorantTokenCipher
{
    string GenerateIv();
    string Encrypt(string plainText, string iv);
    string Decrypt(string cipherText, string iv);
}

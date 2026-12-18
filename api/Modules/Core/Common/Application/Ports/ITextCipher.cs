namespace Tools.Api.Modules.Core.Common.Application.Ports;

// Chiffrement de données sensibles stockées en base, avec la clé du serveur. Protège une copie de
// la base ou une sauvegarde, pas contre qui détient la clé.
public interface ITextCipher
{
    string GenerateIv();
    string Encrypt(string plainText, string iv);
    string Decrypt(string cipherText, string iv);

    // Empreinte stable d'un texte (HMAC-SHA256, hexadécimal) : permet de comparer deux valeurs
    // sans stocker la valeur en clair.
    string Fingerprint(string text);
}

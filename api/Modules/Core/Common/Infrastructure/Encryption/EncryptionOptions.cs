namespace Tools.Api.Modules.Core.Common.Infrastructure.Encryption;

public sealed class EncryptionOptions
{
    public const string SectionName = "Encryption";

    // Clé maître AES-256 en Base64. Laissée vide, elle est reprise de TOOLS_ENCRYPTION_KEY, déjà
    // fournie à tous les environnements.
    public string MasterKey { get; set; } = string.Empty;
}

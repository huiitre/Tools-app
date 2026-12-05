namespace Tools.Api.Modules.Core.Llm.Infrastructure;

// Passerelle compatible OpenAI vers laquelle le module relaie : LiteLLM sur le NAS, LM Studio en dev.
public sealed class LlmOptions
{
    public const string SectionName = "Llm";

    // URL de base, `/v1` compris : le module y ajoute `chat/completions` ou `models`.
    // NAS : conteneur litellm sur network_tools ; dev : LM Studio sur le poste (appsettings.Development.json).
    public string BaseUrl { get; init; } = "http://litellm:4000/v1";

    // Clé de la passerelle (LITELLM_MASTER_KEY), posée dans le compose par `Llm__ApiKey`.
    // Vide en dev : LM Studio n'en demande pas.
    public string? ApiKey { get; init; }

    // Un petit modèle local peut mettre plusieurs minutes à répondre.
    public int TimeoutSeconds { get; init; } = 300;
}

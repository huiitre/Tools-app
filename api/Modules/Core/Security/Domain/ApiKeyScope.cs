namespace Tools.Api.Modules.Core.Security.Domain;

// Droits qu'une clé d'API peut recevoir ; un use case n'est ouvert à une clé que s'il en déclare un.
// Vit dans Security, comme ModuleCode : c'est ici qu'il est consommé.
public enum ApiKeyScope
{
    CoreMailSend,
    CoreNotificationsPublish,
    CoreGameServersSync,
    RiotValorantSync,
    TemtemSync,
    TranslationTranslate,
    HuihuistorePublish,
    CoreLlmChat,
    DofusSync,
    CoreExtractorRun,
    EliteDangerousSync
}

public static class ApiKeyScopes
{
    // Codes stockés dans tools_core.api_key_scopes ; un code publié ne se renomme jamais.
    private static readonly Dictionary<string, ApiKeyScope> ByCode = new(StringComparer.Ordinal)
    {
        ["core.mail:send"] = ApiKeyScope.CoreMailSend,
        ["core.notifications:publish"] = ApiKeyScope.CoreNotificationsPublish,
        ["core.gameservers:sync"] = ApiKeyScope.CoreGameServersSync,
        ["riot.valorant:sync"] = ApiKeyScope.RiotValorantSync,
        ["temtem:sync"] = ApiKeyScope.TemtemSync,
        ["translation:translate"] = ApiKeyScope.TranslationTranslate,
        ["huihuistore:publish"] = ApiKeyScope.HuihuistorePublish,
        ["core.llm:chat"] = ApiKeyScope.CoreLlmChat,
        ["dofus:sync"] = ApiKeyScope.DofusSync,
        ["core.extractors:run"] = ApiKeyScope.CoreExtractorRun,
        ["elite_dangerous:sync"] = ApiKeyScope.EliteDangerousSync
    };

    // Un code inconnu ne vaut jamais un droit.
    public static ApiKeyScope? Parse(string? code) =>
        code is not null && ByCode.TryGetValue(code, out var scope) ? scope : null;

    public static string ToCode(this ApiKeyScope scope) =>
        ByCode.First(entry => entry.Value == scope).Key;

    public static IReadOnlyCollection<string> AllCodes => ByCode.Keys;
}

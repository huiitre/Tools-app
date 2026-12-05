using Tools.Api.Modules.Core.Common.Api.Http;

namespace Tools.Api.Modules.Core.Security.Infrastructure;

// Où un appelant peut présenter sa clé d'API. Lu par le choix du schéma (Auth) et par le schéma
// ApiKey lui-même : les deux voient donc toujours la même clé.
//
// Une seule source est retenue, dans cet ordre :
// 1. `X-Api-Key: tk_…` — la forme de référence ;
// 2. `Authorization: Bearer tk_…` — pour les clients qui ne savent envoyer qu'un Bearer (clients
//    OpenAI, par exemple). Seul le marqueur `tk_` le distingue d'un access token, qui commence
//    toujours par `eyJ` : un JWT en Bearer reste jugé comme avant ;
// 3. la valeur de route `apiKey` — pour les clients qui ne peuvent envoyer aucun en-tête. Seules
//    les routes qui déclarent `{apiKey}` dans leur modèle l'acceptent ; le chemin est masqué
//    partout où il est écrit (LoggableRequestPath).
public static class PresentedApiKey
{
    // Doit rester égal à ApiKeySecret.Marker (un test unitaire le vérifie) : Security ne dépend
    // pas du domaine du module ApiKeys.
    public const string Marker = "tk_";

    private const string BearerScheme = "Bearer ";

    public static string? Read(HttpContext context)
    {
        var header = context.Request.Headers[ApiKeyAuthenticationDefaults.HeaderName].ToString();
        if (!string.IsNullOrWhiteSpace(header))
        {
            return header.Trim();
        }

        var bearer = BearerValue(context);
        if (bearer is not null && bearer.StartsWith(Marker, StringComparison.Ordinal))
        {
            return bearer;
        }

        return context.GetRouteValue(LoggableRequestPath.ApiKeyRouteValue) is string fromRoute
            && !string.IsNullOrWhiteSpace(fromRoute)
                ? fromRoute.Trim()
                : null;
    }

    private static string? BearerValue(HttpContext context)
    {
        var authorization = context.Request.Headers.Authorization.ToString();

        return authorization.StartsWith(BearerScheme, StringComparison.OrdinalIgnoreCase)
            ? authorization[BearerScheme.Length..].Trim()
            : null;
    }
}

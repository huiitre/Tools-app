namespace Tools.Api.Modules.Core.Common.Api.Http;

// Chemin de la requête tel qu'on peut l'écrire quelque part : journal technique, journal
// applicatif, champ `instance` d'une erreur. Une clé d'API présentée dans le chemin (valeur de
// route `apiKey`, voir PresentedApiKey) y est remplacée par un masque : c'est le seul secret qu'un
// chemin puisse porter, et il ne doit jamais quitter la requête.
public static class LoggableRequestPath
{
    // Nom de la valeur de route qui porte une clé d'API. Une route l'active en le déclarant dans
    // son modèle (`.../{apiKey}/...`) ; aucune autre route n'en a.
    public const string ApiKeyRouteValue = "apiKey";

    public const string Mask = "***";

    private static readonly object CacheKey = new();

    // Le premier calcul est gardé pour la requête : le gestionnaire d'exceptions efface les valeurs
    // de route avant de produire l'erreur, et Serilog écrit sa ligne après lui. Sans ce cache, la
    // clé réapparaîtrait en clair dans les deux. Le schéma ApiKey l'appelle dès qu'une clé est
    // présentée, donc toujours avant qu'une erreur ne survienne.
    public static string Of(HttpContext context)
    {
        if (context.Items.TryGetValue(CacheKey, out var cached) && cached is string masked)
        {
            return masked;
        }

        var path = context.Request.Path.Value ?? "";
        if (context.GetRouteValue(ApiKeyRouteValue) is not string key || key.Length == 0)
        {
            return path;
        }

        masked = path.Replace(key, Mask, StringComparison.Ordinal);
        context.Items[CacheKey] = masked;
        return masked;
    }
}

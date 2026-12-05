using Serilog;
using Serilog.Events;
using Tools.Api.Modules.Core.Common.Api.Errors;
using Tools.Api.Modules.Core.Common.Api.Http;

namespace Tools.Api.Composition;

// L'ordre du pipeline HTTP, au même endroit et dans un seul sens de lecture.
//
// C'est la principale raison de ne pas laisser chaque module ajouter ses propres middlewares :
// leur ordre relatif est un comportement, pas un détail d'organisation.
public static class CorePipelineExtensions
{
    public static WebApplication UseCorePipeline(this WebApplication app)
    {
        // Doit précéder tout middleware et tout module qui lit RemoteIpAddress : à partir d'ici,
        // ASP.NET expose l'IP client portée par X-Forwarded-For, mais uniquement si l'émetteur est
        // un proxy explicitement approuvé dans ReverseProxy:TrustedProxies.
        app.UseForwardedHeaders();

        app.UseMiddleware<RequestIdMiddleware>();

        // Une ligne par requête : méthode, chemin, statut et durée. Placée après
        // RequestIdMiddleware pour que l'identifiant de corrélation soit déjà posé, et avant
        // le reste pour englober ce qui échouerait plus loin dans le pipeline.
        app.UseSerilogRequestLogging(options =>
        {
            options.GetLevel = RequestLogLevel;
            options.GetMessageTemplateProperties = RequestLogProperties;
        });

        app.UseExceptionHandler();
        app.UseStatusCodePages();
        app.UseCors(CoreHostExtensions.CorsPolicyName);

        // L'ordre n'est pas négociable : l'authentification identifie l'appelant, l'autorisation
        // décide ensuite si la route lui est ouverte.
        app.UseAuthentication();

        // La FallbackPolicy s'applique aussi aux requêtes qui n'ont atteint aucun endpoint : sans
        // cette garde, une URL inconnue répondrait 401 au lieu de 404. Le front traite les 401 comme
        // une session expirée et tenterait un refresh sur une simple faute de frappe.
        app.Use(async (context, next) =>
        {
            if (context.GetEndpoint() is null)
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }

            await next();
        });

        app.UseAuthorization();

        return app;
    }

    // Les propriétés par défaut de Serilog, sauf le chemin : celui-ci est masqué, une clé d'API
    // pouvant y être présentée (voir LoggableRequestPath). Le chemin reçu en paramètre est ignoré.
    private static IEnumerable<LogEventProperty> RequestLogProperties(
        HttpContext context, string requestPath, double elapsed, int statusCode) =>
    [
        new("RequestMethod", new ScalarValue(context.Request.Method)),
        new("RequestPath", new ScalarValue(LoggableRequestPath.Of(context))),
        new("StatusCode", new ScalarValue(statusCode)),
        new("Elapsed", new ScalarValue(elapsed))
    ];

    // Les sondes sont interrogées par le healthcheck du conteneur et par Watchtower toutes les
    // trente secondes. À `Information`, elles produiraient à elles seules des milliers de lignes
    // par jour et noieraient tout le reste : elles descendent donc à `Verbose`, c'est-à-dire
    // invisibles dans les niveaux configurés.
    private static LogEventLevel RequestLogLevel(HttpContext context, double elapsed, Exception? exception)
    {
        if (exception is not null || context.Response.StatusCode >= StatusCodes.Status500InternalServerError)
        {
            return LogEventLevel.Error;
        }

        var path = context.Request.Path;
        var isDiagnostic = path.StartsWithSegments("/health") || path.StartsWithSegments("/version");

        return isDiagnostic ? LogEventLevel.Verbose : LogEventLevel.Information;
    }
}

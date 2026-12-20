using System.Diagnostics;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Views;

namespace Tools.Api.Modules.EliteDangerous.Galaxy.Application.Usecases;

// Foulé ou non, astre par astre, dans l'ordre demandé : peu d'astres par appel, une réponse gardée un jour.
public sealed class GetBodiesFootfallUseCase(
    UseCaseAuthorizer authorizer,
    IFootfallSource footfallSource,
    IOptions<GalaxyOptions> options,
    IMemoryCache cache,
    ILogger<GetBodiesFootfallUseCase> logger
) : SecuredUseCase(authorizer)
{
    public const int MaxBodies = 6;
    private static readonly TimeSpan CacheDuration = TimeSpan.FromDays(1);
    private static readonly TimeSpan Budget = TimeSpan.FromSeconds(20);

    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    // Seuls les astres renseignés (cache ou source) reviennent ; la source cesse d'être appelée à sa première panne.
    public async Task<List<BodyFootfallView>> Execute(long systemId64, IReadOnlyList<int> bodyIds, CancellationToken cancellationToken)
    {
        if (systemId64 <= 0) throw AppException.Validation("GALAXY_SYSTEM_INVALID", "Identifiant de système invalide.");
        if (bodyIds.Count > MaxBodies)
            throw AppException.Validation("GALAXY_TOO_MANY_BODIES", $"{MaxBodies} astres au plus par appel.");
        if (!options.Value.FootfallLookupEnabled) return [];

        var results = new List<BodyFootfallView>();
        var started = Stopwatch.StartNew();
        var sourceUp = true;
        foreach (var bodyId in bodyIds.Distinct())
        {
            var key = $"elite:footfall:{systemId64}:{bodyId}";
            if (cache.TryGetValue(key, out BodyFootfallView? cached) && cached is not null)
            {
                results.Add(cached);
                continue;
            }
            if (!sourceUp || started.Elapsed > Budget) continue;

            try
            {
                var footfall = await footfallSource.FindFootfall(systemId64, bodyId, cancellationToken);
                cache.Set(key, footfall, CacheDuration);
                results.Add(footfall);
            }
            catch (GalaxySourceUnavailableException error)
            {
                logger.LogWarning("{Message}", error.Message);
                sourceUp = false;
            }
        }
        return results;
    }
}

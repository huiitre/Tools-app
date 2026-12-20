using Microsoft.Extensions.Caching.Memory;
using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Views;

namespace Tools.Api.Modules.EliteDangerous.Galaxy.Application.Usecases;

// Astres connus d'un système : Spansh d'abord, EDSM s'il ne répond pas ou ne connaît aucun astre.
public sealed class GetKnownBodiesUseCase(
    UseCaseAuthorizer authorizer,
    IEnumerable<IKnownBodiesSource> sources,
    IMemoryCache cache,
    ILogger<GetKnownBodiesUseCase> logger
) : SecuredUseCase(authorizer)
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(10);

    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    // Null : aucune source ne connaît d'astre dans ce système.
    public async Task<KnownSystemView?> Execute(long id64, CancellationToken cancellationToken)
    {
        if (id64 <= 0) throw AppException.Validation("GALAXY_SYSTEM_INVALID", "Identifiant de système invalide.");

        var key = $"elite:known-bodies:{id64}";
        if (cache.TryGetValue(key, out KnownSystemView? cached)) return cached;

        var unavailable = 0;
        KnownSystemView? found = null;
        foreach (var source in sources)
        {
            try
            {
                found = await source.FindSystem(id64, cancellationToken);
            }
            catch (GalaxySourceUnavailableException error)
            {
                logger.LogWarning("{Message}", error.Message);
                unavailable++;
                continue;
            }
            if (found is { Bodies.Count: > 0 }) break;
        }

        if (found is { Bodies.Count: 0 }) found = null;
        // Une source muette n'est pas une réponse : on la redemandera au prochain appel.
        if (found is not null || unavailable == 0) cache.Set(key, found, CacheDuration);
        return found;
    }
}

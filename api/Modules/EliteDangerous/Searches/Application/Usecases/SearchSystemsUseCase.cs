using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Searches.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Searches.Domain;

namespace Tools.Api.Modules.EliteDangerous.Searches.Application.Usecases;

// Cherche des systèmes. La même recherche est gardée quelques minutes, pour ne pas la redemander à la source.
public sealed class SearchSystemsUseCase(
    UseCaseAuthorizer authorizer,
    ISystemSearchSource source,
    IMemoryCache cache,
    ILogger<SearchSystemsUseCase> logger
) : SecuredUseCase(authorizer)
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(10);

    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task<SystemSearchResult> Execute(SystemSearchCriteria criteria, GalaxyPosition? originPosition, CancellationToken cancellationToken)
    {
        criteria.Validate();
        if (string.IsNullOrWhiteSpace(criteria.Origin)) throw AppException.Validation("SEARCH_ORIGIN_REQUIRED", "Le système de départ est obligatoire.");

        var key = $"elite:system-search:{JsonSerializer.Serialize(criteria)}:{originPosition}";
        if (cache.TryGetValue(key, out SystemSearchResult? cached) && cached is not null) return cached;

        try
        {
            var result = await source.Search(criteria, originPosition, cancellationToken)
                ?? throw AppException.Validation("SEARCH_REFUSED", "Spansh refuse cette recherche : il ne connaît pas le système de départ ou d'arrivée.");
            cache.Set(key, result, CacheDuration);
            return result;
        }
        catch (GalaxySourceUnavailableException error)
        {
            logger.LogWarning("{Message}", error.Message);
            throw AppException.Unavailable("SEARCH_UNAVAILABLE", "Spansh ne répond pas pour le moment, réessaie dans un instant.");
        }
    }
}

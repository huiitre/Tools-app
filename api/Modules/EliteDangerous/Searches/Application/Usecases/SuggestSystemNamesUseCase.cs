using Microsoft.Extensions.Caching.Memory;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Searches.Application.Ports;

namespace Tools.Api.Modules.EliteDangerous.Searches.Application.Usecases;

// Noms de systèmes proposés pendant la saisie. Une aide : source en panne ou début trop court ne donnent rien, sans erreur.
public sealed class SuggestSystemNamesUseCase(
    UseCaseAuthorizer authorizer,
    ISystemNameSource source,
    IMemoryCache cache,
    ILogger<SuggestSystemNamesUseCase> logger
) : SecuredUseCase(authorizer)
{
    private const int MinLength = 3;
    private const int MaxLength = 100;
    private static readonly TimeSpan CacheDuration = TimeSpan.FromDays(1);

    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task<List<string>> Execute(string? start, CancellationToken cancellationToken)
    {
        var wanted = start?.Trim().ToLowerInvariant() ?? "";
        if (wanted.Length is < MinLength or > MaxLength) return [];

        var key = $"elite:system-names:{wanted}";
        if (cache.TryGetValue(key, out List<string>? cached) && cached is not null) return cached;

        try
        {
            var names = await source.Find(wanted, cancellationToken);
            cache.Set(key, names, CacheDuration);
            return names;
        }
        catch (GalaxySourceUnavailableException error)
        {
            logger.LogWarning("{Message}", error.Message);
            return [];
        }
    }
}

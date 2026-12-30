using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Views;

namespace Tools.Api.Modules.EliteDangerous.Galaxy.Application.Usecases;

// Système habité le plus proche : point de départ pour un site qui ignore les systèmes déserts.
public sealed class GetNearestInhabitedSystemUseCase(
    UseCaseAuthorizer authorizer,
    IInhabitedSystemSource source,
    ILogger<GetNearestInhabitedSystemUseCase> logger
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task<InhabitedSystemView?> Execute(GalacticPosition from, CancellationToken cancellationToken)
    {
        try
        {
            return await source.FindNearest(from, cancellationToken);
        }
        catch (GalaxySourceUnavailableException error)
        {
            logger.LogWarning("{Message}", error.Message);
            throw AppException.Unavailable("GALAXY_INHABITED_UNAVAILABLE", "Spansh ne répond pas pour le moment, réessaie dans un instant.");
        }
    }
}

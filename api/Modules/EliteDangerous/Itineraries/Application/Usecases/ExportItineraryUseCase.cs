using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Itineraries.Application.Ports;

namespace Tools.Api.Modules.EliteDangerous.Itineraries.Application.Usecases;

public sealed class ExportItineraryUseCase(
    UseCaseAuthorizer authorizer,
    IItineraryRepository itineraryRepository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    // Rend la route enregistrée, sans le reste de l'itinéraire ; Tools sait l'importer de nouveau.
    public async Task<string> Execute(Guid itineraryId)
    {
        var routeData = await itineraryRepository.FindRouteDataByIdAndUserId(itineraryId, CurrentUser.UserId);

        return routeData ?? throw AppException.NotFound(
            "ITINERARY_NOT_FOUND",
            $"L'itinéraire {itineraryId} est introuvable.");
    }
}

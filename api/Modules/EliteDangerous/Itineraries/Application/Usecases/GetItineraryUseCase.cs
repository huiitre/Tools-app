using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Itineraries.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Itineraries.Application.Views;

namespace Tools.Api.Modules.EliteDangerous.Itineraries.Application.Usecases;

public sealed class GetItineraryUseCase(
    UseCaseAuthorizer authorizer,
    IItineraryRepository itineraryRepository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task<ItineraryDetailView> Execute(Guid itineraryId)
    {
        // La requête filtre déjà sur l'appelant : l'itinéraire d'un autre est introuvable, pas refusée.
        var itinerary = await itineraryRepository.FindByIdAndUserId(itineraryId, CurrentUser.UserId);

        return itinerary ?? throw ItineraryNotFound(itineraryId);
    }

    private static AppException ItineraryNotFound(Guid itineraryId) =>
        AppException.NotFound("ITINERARY_NOT_FOUND", $"L'itinéraire {itineraryId} est introuvable.");
}

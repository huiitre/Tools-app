using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Itineraries.Application.Ports;

namespace Tools.Api.Modules.EliteDangerous.Itineraries.Application.Usecases;

public sealed class DeleteItineraryUseCase(
    UseCaseAuthorizer authorizer,
    IItineraryRepository itineraryRepository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task Execute(Guid itineraryId)
    {
        // Vérifier avant de supprimer : sans ça, effacer l'itinéraire d'un autre ne dirait rien.
        if (!await itineraryRepository.ExistsByIdAndUserId(itineraryId, CurrentUser.UserId))
        {
            throw AppException.NotFound(
                "ITINERARY_NOT_FOUND",
                $"L'itinéraire {itineraryId} est introuvable.");
        }

        await itineraryRepository.Delete(itineraryId, CurrentUser.UserId);
    }
}

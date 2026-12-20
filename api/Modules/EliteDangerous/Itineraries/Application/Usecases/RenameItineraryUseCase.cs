using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Itineraries.Application.Commands;
using Tools.Api.Modules.EliteDangerous.Itineraries.Application.Ports;

namespace Tools.Api.Modules.EliteDangerous.Itineraries.Application.Usecases;

public sealed class RenameItineraryUseCase(
    UseCaseAuthorizer authorizer,
    IItineraryRepository itineraryRepository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task Execute(Guid itineraryId, RenameItineraryCommand command)
    {
        if (!await itineraryRepository.ExistsByIdAndUserId(itineraryId, CurrentUser.UserId))
        {
            throw AppException.NotFound(
                "ITINERARY_NOT_FOUND",
                $"L'itinéraire {itineraryId} est introuvable.");
        }

        if (string.IsNullOrWhiteSpace(command.Name))
        {
            throw AppException.Validation("ITINERARY_NAME_REQUIRED", "Le nom de l'itinéraire est obligatoire.");
        }

        await itineraryRepository.Rename(itineraryId, CurrentUser.UserId, command.Name.Trim());
    }
}

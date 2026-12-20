using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Itineraries.Application.Commands;
using Tools.Api.Modules.EliteDangerous.Itineraries.Application.Ports;

namespace Tools.Api.Modules.EliteDangerous.Itineraries.Application.Usecases;

public sealed class UpdateProgressUseCase(
    UseCaseAuthorizer authorizer,
    IItineraryRepository itineraryRepository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task Execute(Guid itineraryId, UpdateProgressCommand command)
    {
        if (!await itineraryRepository.ExistsByIdAndUserId(itineraryId, CurrentUser.UserId))
        {
            throw AppException.NotFound(
                "ITINERARY_NOT_FOUND",
                $"L'itinéraire {itineraryId} est introuvable.");
        }

        // Corps omis dans la requête : la colonne est NOT NULL, on écrit une liste vide.
        var bodiesDone = command.CurrentBodiesDone ?? [];

        await itineraryRepository.UpdateProgress(
            itineraryId,
            CurrentUser.UserId,
            command.CurrentSystemIndex,
            bodiesDone);
    }
}

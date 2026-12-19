using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Itineraries.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Itineraries.Application.Views;

namespace Tools.Api.Modules.EliteDangerous.Itineraries.Application.Usecases;

public sealed class ListItinerariesUseCase(
    UseCaseAuthorizer authorizer,
    IItineraryRepository itineraryRepository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    // Le propriétaire n'est pas un argument : c'est l'appelant validé, hors de portée du client.
    public Task<List<ItinerarySummaryView>> Execute()
    {
        return itineraryRepository.FindAllByUserId(CurrentUser.UserId);
    }
}

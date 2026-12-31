using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Markets.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Markets.Domain;

namespace Tools.Api.Modules.EliteDangerous.Markets.Application.Usecases;

// Stations qui offrent un service dans des systèmes donnés, stations spatiales d'abord.
public sealed class ListServiceStationsUseCase(UseCaseAuthorizer authorizer, IStationOfferRepository repository)
    : SecuredUseCase(authorizer)
{
    private const int MaxSystems = 100;
    private const int StationsPerSystem = 2;

    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public Task<List<StationPlace>> Execute(IReadOnlyCollection<long> systemAddresses, StationService service, bool inSpace)
    {
        if (systemAddresses.Count is 0 or > MaxSystems)
        {
            throw AppException.Validation("MARKET_SYSTEMS_INVALID", $"Entre 1 et {MaxSystems} systèmes par demande.");
        }
        if (!Enum.IsDefined(service)) throw AppException.Validation("STATION_SERVICE_INVALID", "Service de station inconnu.");

        return repository.FindStations(systemAddresses, service, inSpace, StationsPerSystem);
    }
}

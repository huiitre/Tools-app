using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Markets.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Markets.Domain;

namespace Tools.Api.Modules.EliteDangerous.Markets.Application.Usecases;

// Où vendre des marchandises à bas prix dans des systèmes donnés, pour saper une Puissance.
public sealed class ListCheapGoodsBuyersUseCase(UseCaseAuthorizer authorizer, IStationOfferRepository repository)
    : SecuredUseCase(authorizer)
{
    // Prix au-delà duquel la vente ne compte plus comme une inondation du marché.
    private const int MaxPrice = 500;
    // Au-delà, la demande ne veut plus rien dire.
    private const int MaxAgeDays = 30;
    private const int MaxSystems = 100;
    private const int OffersPerSystem = 3;

    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public Task<List<StationOffer>> Execute(IReadOnlyCollection<long> systemAddresses)
    {
        if (systemAddresses.Count is 0 or > MaxSystems)
        {
            throw AppException.Validation("MARKET_SYSTEMS_INVALID", $"Entre 1 et {MaxSystems} systèmes par demande.");
        }

        return repository.FindCheapGoodsBuyers(systemAddresses, MaxPrice, DateTime.UtcNow.AddDays(-MaxAgeDays), OffersPerSystem);
    }
}

using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Tools.Api.Modules.EliteDangerous.Markets.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Markets.Domain;

namespace Tools.Api.Modules.EliteDangerous.Markets.Application.Usecases;

// Où acheter des marchandises rares près d'une position, avec le dernier stock relevé.
public sealed class ListRareGoodsUseCase(UseCaseAuthorizer authorizer, IStationOfferRepository repository) : SecuredUseCase(authorizer)
{
    private const int MaxOffers = 30;

    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public Task<List<StationOffer>> Execute(GalacticPosition from) => repository.FindRareGoods(from, MaxOffers);
}

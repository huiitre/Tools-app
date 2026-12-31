using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Tools.Api.Modules.EliteDangerous.Markets.Application.Usecases;
using Tools.Api.Modules.EliteDangerous.Markets.Domain;

namespace Tools.Api.Modules.EliteDangerous.Markets.Api;

[ApiController]
[Route("elite-dangerous/markets")]
public sealed class MarketsController : ControllerBase
{
    [HttpGet("rare-goods")]
    public Task<List<StationOffer>> ListRareGoods(
        [FromServices] ListRareGoodsUseCase listRareGoodsUseCase,
        [FromQuery, BindRequired] double x,
        [FromQuery, BindRequired] double y,
        [FromQuery, BindRequired] double z)
    {
        return listRareGoodsUseCase.Execute(new GalacticPosition(x, y, z));
    }

    // systems : SystemAddress, répétable.
    [HttpGet("cheap-goods-buyers")]
    public Task<List<StationOffer>> ListCheapGoodsBuyers(
        [FromServices] ListCheapGoodsBuyersUseCase listCheapGoodsBuyersUseCase, [FromQuery] long[] systems)
    {
        return listCheapGoodsBuyersUseCase.Execute(systems);
    }

    // systems : SystemAddress, répétable.
    [HttpGet("stations")]
    public Task<List<StationPlace>> ListServiceStations(
        [FromServices] ListServiceStationsUseCase listServiceStationsUseCase,
        [FromQuery] long[] systems,
        [FromQuery, BindRequired] StationService service,
        [FromQuery] bool inSpace)
    {
        return listServiceStationsUseCase.Execute(systems, service, inSpace);
    }
}

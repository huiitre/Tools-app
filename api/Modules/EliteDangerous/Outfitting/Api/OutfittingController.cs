using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Tools.Api.Modules.EliteDangerous.Outfitting.Application.Usecases;
using Tools.Api.Modules.EliteDangerous.Outfitting.Domain;

namespace Tools.Api.Modules.EliteDangerous.Outfitting.Api;

// Équipement : composer un vaisseau du jeu, possédé ou non, voir sa fiche et l'enregistrer en projet.
[ApiController]
[Route("elite-dangerous/outfitting")]
public sealed class OutfittingController : ControllerBase
{
    [HttpGet("ships")]
    public Task<List<ShipOffer>> Ships([FromServices] ListShipOffersUseCase listShipOffersUseCase)
    {
        return listShipOffersUseCase.Execute();
    }

    [HttpGet("ships/{symbol}")]
    public Task<BuildSheet> StockShip([FromServices] GetStockShipUseCase getStockShipUseCase, string symbol)
    {
        return getStockShipUseCase.Execute(symbol);
    }

    [HttpGet("ships/{symbol}/slots/{slot}/modules")]
    public Task<List<FittedModule>> SlotModules([FromServices] ListSlotModulesUseCase listSlotModulesUseCase, string symbol, string slot)
    {
        return listSlotModulesUseCase.Execute(symbol, slot);
    }

    [HttpGet("commanders/{commanderFid}/ships/{shipId:int}")]
    public Task<BuildSheet> FleetShip([FromServices] GetFleetShipUseCase getFleetShipUseCase, string commanderFid, int shipId)
    {
        return getFleetShipUseCase.Execute(commanderFid, shipId);
    }

    // N'enregistre rien : rappelée à chaque changement de module.
    [HttpPost("evaluate")]
    public Task<BuildSheet> Evaluate([FromServices] EvaluateBuildUseCase evaluateBuildUseCase, [Required] EvaluateBuildRequest request)
    {
        return evaluateBuildUseCase.Execute(request.Ship, request.Modules);
    }

    // En POST pour la liste de modules ; n'enregistre rien.
    [HttpPost("module-sellers")]
    public Task<ModuleSellers> ModuleSellers(
        [FromServices] ListModuleSellersUseCase listModuleSellersUseCase, [Required] ModuleSellersRequest request, CancellationToken cancellationToken)
    {
        return listModuleSellersUseCase.Execute(request.Modules, request.Ship, new GalacticPosition(request.X, request.Y, request.Z), request.Refresh, cancellationToken);
    }

    // En POST pour la liste de modules ; n'enregistre rien dans Tools.
    [HttpPost("seller-search-page")]
    public Task<SellerSearchPage> SellerSearchPage(
        [FromServices] CreateSellerSearchPageUseCase createSellerSearchPageUseCase, [Required] SellerSearchPageRequest request,
        CancellationToken cancellationToken)
    {
        return createSellerSearchPageUseCase.Execute(
            request.Modules, request.Ship, new GalacticPosition(request.X, request.Y, request.Z), request.FleetCarriers, cancellationToken);
    }

    [HttpGet("builds")]
    public Task<List<ShipBuild>> Builds([FromServices] ListShipBuildsUseCase listShipBuildsUseCase)
    {
        return listShipBuildsUseCase.Execute();
    }

    [HttpPost("builds")]
    public Task<ShipBuild> AddBuild([FromServices] AddShipBuildUseCase addShipBuildUseCase, [Required] NewShipBuildRequest request)
    {
        return addShipBuildUseCase.Execute(new NewShipBuild(request.CommanderFid, request.Name, request.Ship, request.SourceShipId, request.Modules));
    }

    [HttpPut("builds/{buildId:long}")]
    public Task<ShipBuild> UpdateBuild(
        [FromServices] UpdateShipBuildUseCase updateShipBuildUseCase, long buildId, [Required] ShipBuildChangeRequest request)
    {
        return updateShipBuildUseCase.Execute(buildId, request.Name, request.Modules);
    }

    [HttpDelete("builds/{buildId:long}")]
    public async Task<IActionResult> DeleteBuild([FromServices] DeleteShipBuildUseCase deleteShipBuildUseCase, long buildId)
    {
        await deleteShipBuildUseCase.Execute(buildId);
        return NoContent();
    }
}

public sealed record EvaluateBuildRequest([Required, MaxLength(50)] string Ship, [Required, MaxLength(100)] List<BuildModule> Modules);

// Ship : vaisseau à acheter avec les modules, null s'il est déjà possédé.
public sealed record ModuleSellersRequest(
    [Required, MaxLength(50)] List<string> Modules, [MaxLength(50)] string? Ship, double X, double Y, double Z, bool Refresh);

public sealed record SellerSearchPageRequest(
    [Required, MaxLength(50)] List<string> Modules, [MaxLength(50)] string? Ship, double X, double Y, double Z, bool FleetCarriers);

public sealed record NewShipBuildRequest(
    [Required, MaxLength(32)] string CommanderFid,
    [Required, MaxLength(100)] string Name,
    [Required, MaxLength(50)] string Ship,
    int? SourceShipId,
    [Required, MaxLength(100)] List<BuildModule> Modules);

public sealed record ShipBuildChangeRequest([Required, MaxLength(100)] string Name, [Required, MaxLength(100)] List<BuildModule> Modules);

using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Tools.Api.Modules.EliteDangerous.Engineering.Application.Usecases;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Api;

// Ingénierie : état du commandant lu dans le journal du jeu (stocks, ingénieurs, équipement des vaisseaux).
[ApiController]
[Route("elite-dangerous/engineering")]
public class EngineeringController : ControllerBase
{
    [HttpGet("states")]
    public Task<List<CommanderEngineering>> List([FromServices] ListEngineeringStatesUseCase listEngineeringStatesUseCase)
    {
        return listEngineeringStatesUseCase.Execute();
    }

    // Rejouable : un relevé plus ancien que celui déjà connu est ignoré.
    [HttpPut("state")]
    public Task<CommanderEngineering> RecordState(
        [FromServices] RecordEngineeringStateUseCase recordEngineeringStateUseCase,
        [Required] EngineeringStateRequest request)
    {
        return recordEngineeringStateUseCase.Execute(request.CommanderFid, request.CommanderName, request.ToObservation());
    }

    [HttpGet("fleet")]
    public Task<List<EngineeringFleet>> Fleet([FromServices] ListEngineeringFleetUseCase listEngineeringFleetUseCase)
    {
        return listEngineeringFleetUseCase.Execute();
    }

    [HttpGet("blueprints")]
    public Task<List<Blueprint>> Blueprints([FromServices] ListShipBlueprintsUseCase listShipBlueprintsUseCase)
    {
        return listShipBlueprintsUseCase.Execute();
    }

    [HttpGet("wishlist")]
    public Task<List<WishlistLine>> Wishlist([FromServices] ListWishlistUseCase listWishlistUseCase)
    {
        return listWishlistUseCase.Execute();
    }

    [HttpPost("wishlist")]
    public Task<WishlistLine> AddToWishlist(
        [FromServices] AddWishlistLineUseCase addWishlistLineUseCase,
        [Required] WishlistLineRequest request)
    {
        return addWishlistLineUseCase.Execute(request.ToLine());
    }

    [HttpPut("wishlist/{lineId:long}")]
    public Task<WishlistLine> UpdateWishlistLine(
        [FromServices] UpdateWishlistLineUseCase updateWishlistLineUseCase,
        long lineId,
        [Required] WishlistChangeRequest request)
    {
        return updateWishlistLineUseCase.Execute(lineId, request.Blueprint, request.Rolls, request.Experimental);
    }

    [HttpGet("crafts")]
    public Task<List<CraftRecipe>> Crafts([FromServices] ListCraftRecipesUseCase listCraftRecipesUseCase)
    {
        return listCraftRecipesUseCase.Execute();
    }

    [HttpGet("items")]
    public Task<List<StoredItem>> Items([FromServices] ListStoredItemsUseCase listStoredItemsUseCase)
    {
        return listStoredItemsUseCase.Execute();
    }

    [HttpGet("craft-wishes")]
    public Task<List<CraftWish>> CraftWishes([FromServices] ListCraftWishesUseCase listCraftWishesUseCase)
    {
        return listCraftWishesUseCase.Execute();
    }

    // Rejouable : la quantité envoyée remplace l'ancienne, 0 retire la recette.
    [HttpPut("craft-wishes")]
    public async Task<IActionResult> SaveCraftWish(
        [FromServices] SaveCraftWishUseCase saveCraftWishUseCase,
        [Required] CraftWishRequest request)
    {
        await saveCraftWishUseCase.Execute(request.ToWish());
        return NoContent();
    }

    // Position du commandant, qui ordonne les visites ; absente : Sol.
    [HttpGet("engineer-plans")]
    public Task<List<EngineerPlan>> EngineerPlans(
        [FromServices] ListEngineerPlansUseCase listEngineerPlansUseCase,
        double x = 0,
        double y = 0,
        double z = 0)
    {
        return listEngineerPlansUseCase.Execute(new GalacticPosition(x, y, z));
    }

    // Position du commandant, obligatoire : sans elle, « le plus proche » n'a pas de sens.
    [HttpGet("nearest-traders")]
    public Task<List<NearestTrader>> NearestTraders(
        [FromServices] ListNearestTradersUseCase listNearestTradersUseCase,
        [BindRequired] double x,
        [BindRequired] double y,
        [BindRequired] double z,
        CancellationToken cancellationToken)
    {
        return listNearestTradersUseCase.Execute(new GalacticPosition(x, y, z), cancellationToken);
    }

    // shipId et buildId absents : toute la wishlist.
    [HttpGet("shopping-list")]
    public Task<List<ShoppingList>> ShoppingLists(
        [FromServices] ListShoppingListsUseCase listShoppingListsUseCase,
        [FromQuery] int? shipId,
        [FromQuery] long? buildId)
    {
        return listShoppingListsUseCase.Execute(shipId, buildId);
    }

    [HttpDelete("wishlist/{lineId:long}")]
    public async Task<IActionResult> RemoveFromWishlist(
        [FromServices] RemoveWishlistLineUseCase removeWishlistLineUseCase,
        long lineId)
    {
        await removeWishlistLineUseCase.Execute(lineId);
        return NoContent();
    }
}

// DTO entrant : ASP.NET applique ces règles avant d'appeler l'action. Un relevé absent ne change rien.
public sealed record EngineeringStateRequest(
    [Required, MaxLength(32)] string CommanderFid,
    [Required, MaxLength(255)] string CommanderName,
    MaterialStock? Materials,
    ShipLockerStock? ShipLocker,
    CargoStock? Cargo,
    EngineerStandings? Engineers,
    [MaxLength(500)] List<CommanderShip>? Ships,
    [MaxLength(500)] List<SoldShip>? SoldShips)
{
    public EngineeringObservation ToObservation() =>
        new(Materials, ShipLocker, Cargo, Engineers, Ships ?? [], SoldShips ?? []);
}

// Rolls : essais voulus pour les grades 1 à 5 (0 = grade non voulu).
public sealed record WishlistLineRequest(
    [Required, MaxLength(32)] string CommanderFid,
    int? ShipId,
    [MaxLength(50)] string? Slot,
    [MaxLength(100)] string? Module,
    [Required, MaxLength(100)] string Target,
    [MaxLength(255)] string? Blueprint,
    [Required] List<int> Rolls,
    [MaxLength(255)] string? Experimental)
{
    public NewWishlistLine ToLine() => new(CommanderFid, ShipId, Slot, Module, Target, Blueprint, Rolls, Experimental);
}

public sealed record CraftWishRequest(
    [Required, MaxLength(32)] string CommanderFid,
    [Required, MaxLength(30)] string Kind,
    [Required, MaxLength(100)] string Target,
    [Required, MaxLength(255)] string Name,
    int? Grade,
    int Quantity)
{
    public CraftWish ToWish() => new(CommanderFid, Kind, Target, Name, Grade, Quantity);
}

public sealed record WishlistChangeRequest(
    [MaxLength(255)] string? Blueprint,
    [Required] List<int> Rolls,
    [MaxLength(255)] string? Experimental);

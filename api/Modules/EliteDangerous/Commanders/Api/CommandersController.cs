using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Tools.Api.Modules.EliteDangerous.Commanders.Application.Usecases;
using Tools.Api.Modules.EliteDangerous.Commanders.Domain;

namespace Tools.Api.Modules.EliteDangerous.Commanders.Api;

// État du commandant lu dans le journal du jeu : stocks, ingénieurs, équipement des vaisseaux.
// Adresses gardées sous « engineering » : les applications déjà installées les appellent.
[ApiController]
[Route("elite-dangerous/engineering")]
public class CommandersController : ControllerBase
{
    [HttpGet("states")]
    public Task<List<CommanderState>> List([FromServices] ListCommanderStatesUseCase listCommanderStatesUseCase)
    {
        return listCommanderStatesUseCase.Execute();
    }

    // Rejouable : un relevé plus ancien que celui déjà connu est ignoré.
    [HttpPut("state")]
    public Task<CommanderState> RecordState(
        [FromServices] RecordCommanderStateUseCase recordCommanderStateUseCase,
        [Required] CommanderStateRequest request)
    {
        return recordCommanderStateUseCase.Execute(request.CommanderFid, request.CommanderName, request.ToObservation());
    }
}

// DTO entrant : ASP.NET applique ces règles avant d'appeler l'action. Un relevé absent ne change rien.
public sealed record CommanderStateRequest(
    [Required, MaxLength(32)] string CommanderFid,
    [Required, MaxLength(255)] string CommanderName,
    MaterialStock? Materials,
    ShipLockerStock? ShipLocker,
    CargoStock? Cargo,
    EngineerStandings? Engineers,
    [MaxLength(500)] List<CommanderShip>? Ships,
    [MaxLength(500)] List<SoldShip>? SoldShips)
{
    public CommanderObservation ToObservation() =>
        new(Materials, ShipLocker, Cargo, Engineers, Ships ?? [], SoldShips ?? []);
}

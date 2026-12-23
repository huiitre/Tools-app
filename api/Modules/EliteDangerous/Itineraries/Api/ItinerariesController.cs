using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Text;
using Tools.Api.Modules.EliteDangerous.Itineraries.Application.Commands;
using Tools.Api.Modules.EliteDangerous.Itineraries.Application.Usecases;
using Tools.Api.Modules.EliteDangerous.Itineraries.Application.Views;

namespace Tools.Api.Modules.EliteDangerous.Itineraries.Api;

// Itinéraires planifiés d'Elite Dangerous.
//
// Les use cases sont résolus par action ([FromServices]) : un use case sécurisé applique son
// contrôle dès sa construction, une action ne doit donc construire que celui dont elle se sert.
[ApiController]
[Route("elite-dangerous/itineraries")]
public class ItinerariesController : ControllerBase
{
    [HttpGet]
    public Task<List<ItinerarySummaryView>> List(
        [FromServices] ListItinerariesUseCase listItinerariesUseCase
    )
    {
        return listItinerariesUseCase.Execute();
    }

    [HttpGet("{itineraryId:guid}")]
    public Task<ItineraryDetailView> Get(
        [FromServices] GetItineraryUseCase getItineraryUseCase,
        [FromRoute] Guid itineraryId
    )
    {
        return getItineraryUseCase.Execute(itineraryId);
    }

    // Le fichier arrive en multipart : sa lecture est la seule entrée/sortie de l'import, l'analyse
    // qui suit ne travaille que sur des octets déjà en mémoire.
    [HttpPost]
    public async Task<IActionResult> Import(
        [FromServices] ImportItineraryUseCase importItineraryUseCase,
        [FromForm] ImportItineraryRequest request
    )
    {
        using var content = new MemoryStream();
        await request.File.CopyToAsync(content);

        var itineraryIds = await importItineraryUseCase.Execute(new ImportItineraryCommand(
            content.ToArray(),
            request.File.FileName,
            request.Source,
            request.Name));

        // « id » reste le premier itinéraire créé ; « ids » les donne tous.
        return CreatedAtAction(nameof(Get), new { itineraryId = itineraryIds[0] }, new { id = itineraryIds[0], ids = itineraryIds });
    }

    [HttpPatch("{itineraryId:guid}/progress")]
    public async Task<IActionResult> UpdateProgress(
        [FromServices] UpdateProgressUseCase updateProgressUseCase,
        [FromRoute] Guid itineraryId,
        UpdateProgressRequest request
    )
    {
        // Le tableau absent vaut « aucun corps fait » : la colonne est NOT NULL.
        await updateProgressUseCase.Execute(
            itineraryId,
            new UpdateProgressCommand(request.CurrentSystemIndex, request.CurrentBodiesDone ?? []));

        return NoContent();
    }

    [HttpPatch("{itineraryId:guid}/name")]
    public async Task<IActionResult> Rename(
        [FromServices] RenameItineraryUseCase renameItineraryUseCase,
        [FromRoute] Guid itineraryId,
        RenameItineraryRequest request
    )
    {
        await renameItineraryUseCase.Execute(itineraryId, new RenameItineraryCommand(request.Name));

        return NoContent();
    }

    [HttpGet("{itineraryId:guid}/export")]
    public async Task<IActionResult> Export(
        [FromServices] ExportItineraryUseCase exportItineraryUseCase,
        [FromRoute] Guid itineraryId
    )
    {
        var routeData = await exportItineraryUseCase.Execute(itineraryId);

        return File(
            Encoding.UTF8.GetBytes(routeData),
            "application/json",
            $"itinerary-{itineraryId}.json");
    }

    [HttpDelete("{itineraryId:guid}")]
    public async Task<IActionResult> Delete(
        [FromServices] DeleteItineraryUseCase deleteItineraryUseCase,
        [FromRoute] Guid itineraryId
    )
    {
        await deleteItineraryUseCase.Execute(itineraryId);

        return NoContent();
    }
}

// DTO entrants : ASP.NET applique ces règles avant d'appeler l'action.
public sealed record ImportItineraryRequest(
    [Required] IFormFile File,
    [Required] string Source,
    string? Name);

public sealed record UpdateProgressRequest(
    int CurrentSystemIndex,
    List<long>? CurrentBodiesDone);

public sealed record RenameItineraryRequest([Required] string Name);

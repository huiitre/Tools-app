using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Tools.Api.Modules.Dofus.Items.Application.Views;
using Tools.Api.Modules.Dofus.Workshops.Application.Commands;
using Tools.Api.Modules.Dofus.Workshops.Application.Usecases;
using Tools.Api.Modules.Dofus.Workshops.Application.Views;

namespace Tools.Api.Modules.Dofus.Workshops.Api;

[ApiController]
[Route("dofus/workshops")]
public class DofusWorkshopsController : ControllerBase
{
    [HttpGet]
    public Task<List<WorkshopView>> List(
        [FromServices] ListWorkshopsUseCase listWorkshopsUseCase,
        [FromHeader(Name = DofusHeaders.GameVersionId), BindRequired] int gameVersionId
    )
    {
        return listWorkshopsUseCase.Execute(gameVersionId);
    }

    [HttpGet("{workshopId:long}")]
    public Task<WorkshopDetailView> Detail(
        [FromServices] GetWorkshopDetailUseCase getWorkshopDetailUseCase,
        [FromHeader(Name = DofusHeaders.GameVersionId), BindRequired] int gameVersionId,
        [FromRoute] long workshopId
    )
    {
        return getWorkshopDetailUseCase.Execute(workshopId, gameVersionId);
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromServices] CreateWorkshopUseCase createWorkshopUseCase,
        [FromHeader(Name = DofusHeaders.GameVersionId), BindRequired] int gameVersionId,
        CreateWorkshopRequest request
    )
    {
        var workshop = await createWorkshopUseCase.Execute(new CreateWorkshopCommand(gameVersionId, request.Name));

        return StatusCode(StatusCodes.Status201Created, workshop);
    }

    [HttpPatch("{workshopId:long}")]
    public Task<WorkshopView> Update(
        [FromServices] UpdateWorkshopUseCase updateWorkshopUseCase,
        [FromRoute] long workshopId,
        UpdateWorkshopRequest request
    )
    {
        return updateWorkshopUseCase.Execute(new UpdateWorkshopCommand(workshopId, request.Name, request.Active, request.Pinned));
    }

    [HttpDelete("{workshopId:long}")]
    public async Task<IActionResult> Delete(
        [FromServices] DeleteWorkshopUseCase deleteWorkshopUseCase,
        [FromRoute] long workshopId
    )
    {
        await deleteWorkshopUseCase.Execute(workshopId);

        return NoContent();
    }

    [HttpPost("{workshopId:long}/tags")]
    public async Task<IActionResult> AddTags(
        [FromServices] AddTagsToWorkshopUseCase addTagsToWorkshopUseCase,
        [FromRoute] long workshopId,
        [FromBody] List<long> tagIds
    )
    {
        await addTagsToWorkshopUseCase.Execute(workshopId, tagIds);

        return NoContent();
    }

    [HttpDelete("{workshopId:long}/tags/{tagId:long}")]
    public async Task<IActionResult> RemoveTag(
        [FromServices] RemoveTagFromWorkshopUseCase removeTagFromWorkshopUseCase,
        [FromRoute] long workshopId,
        [FromRoute] long tagId
    )
    {
        await removeTagFromWorkshopUseCase.Execute(workshopId, tagId);

        return NoContent();
    }

    [HttpGet("{workshopId:long}/items/search")]
    public Task<List<ItemView>> SearchCraftableItems(
        [FromServices] SearchCraftableItemsUseCase searchCraftableItemsUseCase,
        [FromHeader(Name = DofusHeaders.GameVersionId), BindRequired] int gameVersionId,
        [FromRoute] long workshopId,
        [FromQuery] string? query
    )
    {
        return searchCraftableItemsUseCase.Execute(gameVersionId, workshopId, query);
    }

    [HttpPost("{workshopId:long}/items")]
    public async Task<IActionResult> AddItems(
        [FromServices] AddItemsToWorkshopUseCase addItemsToWorkshopUseCase,
        [FromHeader(Name = DofusHeaders.GameVersionId), BindRequired] int gameVersionId,
        [FromRoute] long workshopId,
        [FromBody] List<long> itemIds
    )
    {
        var items = await addItemsToWorkshopUseCase.Execute(workshopId, gameVersionId, itemIds);

        return StatusCode(StatusCodes.Status201Created, items);
    }

    [HttpDelete("{workshopId:long}/items/{workshopItemId:long}")]
    public async Task<IActionResult> DeleteItem(
        [FromServices] DeleteWorkshopItemUseCase deleteWorkshopItemUseCase,
        [FromRoute] long workshopId,
        [FromRoute] long workshopItemId
    )
    {
        await deleteWorkshopItemUseCase.Execute(workshopId, workshopItemId);

        return NoContent();
    }

    [HttpPatch("{workshopId:long}/items/{workshopItemId:long}/quantity/{quantity:int}")]
    public async Task<IActionResult> UpdateItemQuantity(
        [FromServices] UpdateWorkshopItemQuantityUseCase updateWorkshopItemQuantityUseCase,
        [FromRoute] long workshopId,
        [FromRoute] long workshopItemId,
        [FromRoute] int quantity
    )
    {
        await updateWorkshopItemQuantityUseCase.Execute(workshopId, workshopItemId, quantity);

        return Ok();
    }

    [HttpPost("{workshopId:long}/items/{workshopItemId:long}/ingredients/{ingredientId:long}/craft")]
    public async Task<IActionResult> CraftIngredient(
        [FromServices] CraftIngredientUseCase craftIngredientUseCase,
        [FromRoute] long workshopId,
        [FromRoute] long workshopItemId,
        [FromRoute] long ingredientId
    )
    {
        var ingredients = await craftIngredientUseCase.Execute(workshopId, workshopItemId, ingredientId);

        return StatusCode(StatusCodes.Status201Created, ingredients);
    }

    [HttpDelete("{workshopId:long}/ingredients/{ingredientId:long}/crafted")]
    public async Task<IActionResult> UncraftIngredient(
        [FromServices] UncraftIngredientUseCase uncraftIngredientUseCase,
        [FromRoute] long workshopId,
        [FromRoute] long ingredientId
    )
    {
        await uncraftIngredientUseCase.Execute(workshopId, ingredientId);

        return NoContent();
    }

    [HttpPatch("{workshopId:long}/ingredients/{ingredientId:long}/obtained/{quantityObtained:int}")]
    public async Task<IActionResult> UpdateIngredientQuantityObtained(
        [FromServices] UpdateIngredientQuantityObtainedUseCase updateIngredientQuantityObtainedUseCase,
        [FromRoute] long workshopId,
        [FromRoute] long ingredientId,
        [FromRoute] int quantityObtained
    )
    {
        await updateIngredientQuantityObtainedUseCase.Execute(workshopId, ingredientId, quantityObtained);

        return Ok();
    }

    [HttpPost("{workshopId:long}/links")]
    public async Task<IActionResult> AddLink(
        [FromServices] AddWorkshopLinkUseCase addWorkshopLinkUseCase,
        [FromRoute] long workshopId,
        AddWorkshopLinkRequest request
    )
    {
        var link = await addWorkshopLinkUseCase.Execute(workshopId, request.Source, request.Url);

        return StatusCode(StatusCodes.Status201Created, link);
    }

    [HttpPut("{workshopId:long}/links/{linkId:long}")]
    public Task<WorkshopLinkView> UpdateLink(
        [FromServices] UpdateWorkshopLinkUseCase updateWorkshopLinkUseCase,
        [FromRoute] long workshopId,
        [FromRoute] long linkId,
        UpdateWorkshopLinkRequest request
    )
    {
        return updateWorkshopLinkUseCase.Execute(workshopId, linkId, request.Url, request.Label);
    }

    [HttpDelete("{workshopId:long}/links/{linkId:long}")]
    public async Task<IActionResult> DeleteLink(
        [FromServices] DeleteWorkshopLinkUseCase deleteWorkshopLinkUseCase,
        [FromRoute] long workshopId,
        [FromRoute] long linkId
    )
    {
        await deleteWorkshopLinkUseCase.Execute(workshopId, linkId);

        return NoContent();
    }

    [HttpPost("{workshopId:long}/breeds")]
    public Task<WorkshopView> AddBreeds(
        [FromServices] AddBreedsToWorkshopUseCase addBreedsToWorkshopUseCase,
        [FromHeader(Name = DofusHeaders.GameVersionId), BindRequired] int gameVersionId,
        [FromRoute] long workshopId,
        [FromBody] List<long> breedIds
    )
    {
        return addBreedsToWorkshopUseCase.Execute(workshopId, gameVersionId, breedIds);
    }

    [HttpDelete("{workshopId:long}/breeds/{breedId:long}")]
    public async Task<IActionResult> RemoveBreed(
        [FromServices] RemoveBreedFromWorkshopUseCase removeBreedFromWorkshopUseCase,
        [FromRoute] long workshopId,
        [FromRoute] long breedId
    )
    {
        await removeBreedFromWorkshopUseCase.Execute(workshopId, breedId);

        return NoContent();
    }

    [HttpPost("{workshopId:long}/jobs")]
    public Task<WorkshopView> AddJobs(
        [FromServices] AddJobsToWorkshopUseCase addJobsToWorkshopUseCase,
        [FromHeader(Name = DofusHeaders.GameVersionId), BindRequired] int gameVersionId,
        [FromRoute] long workshopId,
        [FromBody] List<long> jobIds
    )
    {
        return addJobsToWorkshopUseCase.Execute(workshopId, gameVersionId, jobIds);
    }

    [HttpDelete("{workshopId:long}/jobs/{jobId:long}")]
    public async Task<IActionResult> RemoveJob(
        [FromServices] RemoveJobFromWorkshopUseCase removeJobFromWorkshopUseCase,
        [FromRoute] long workshopId,
        [FromRoute] long jobId
    )
    {
        await removeJobFromWorkshopUseCase.Execute(workshopId, jobId);

        return NoContent();
    }

    [HttpPost("{workshopId:long}/import")]
    public async Task<IActionResult> Import(
        [FromServices] ImportWorkshopUseCase importWorkshopUseCase,
        [FromHeader(Name = DofusHeaders.GameVersionId), BindRequired] int gameVersionId,
        [FromRoute] long workshopId,
        ImportWorkshopRequest request
    )
    {
        var workshop = await importWorkshopUseCase.Execute(new ImportWorkshopCommand(
            workshopId,
            gameVersionId,
            request.Name,
            request.BreedIds ?? [],
            request.JobIds ?? [],
            request.TagIds ?? [],
            (request.Links ?? []).Select(link => new ImportWorkshopLink(link.Source, link.Url, link.Label)).ToList()));

        return StatusCode(StatusCodes.Status201Created, workshop);
    }

    public sealed record CreateWorkshopRequest(string? Name);

    // Source : DOFUSBOOK ou CUSTOM.
    public sealed record AddWorkshopLinkRequest(string? Source, string? Url);

    public sealed record UpdateWorkshopLinkRequest(string? Url, string? Label);

    public sealed record ImportWorkshopRequest(
        string? Name,
        List<long>? BreedIds,
        List<long>? JobIds,
        List<long>? TagIds,
        List<ImportWorkshopLinkRequest>? Links);

    public sealed record ImportWorkshopLinkRequest(string? Source, string? Url, string? Label);

    // Active et Pinned absents = inchangés ; le nom est toujours exigé.
    public sealed record UpdateWorkshopRequest(string? Name, bool? Active, bool? Pinned);
}

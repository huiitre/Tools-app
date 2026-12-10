using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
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

    public sealed record CreateWorkshopRequest(string? Name);

    // Active et Pinned absents = inchangés ; le nom est toujours exigé.
    public sealed record UpdateWorkshopRequest(string? Name, bool? Active, bool? Pinned);
}

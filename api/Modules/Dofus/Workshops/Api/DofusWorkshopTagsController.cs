using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Tools.Api.Modules.Dofus.Workshops.Application.Commands;
using Tools.Api.Modules.Dofus.Workshops.Application.Usecases;
using Tools.Api.Modules.Dofus.Workshops.Application.Views;

namespace Tools.Api.Modules.Dofus.Workshops.Api;

[ApiController]
[Route("dofus/workshop/tags")]
public class DofusWorkshopTagsController : ControllerBase
{
    [HttpGet]
    public Task<List<WorkshopTagView>> List(
        [FromServices] ListWorkshopTagsUseCase listWorkshopTagsUseCase,
        [FromHeader(Name = DofusHeaders.GameVersionId), BindRequired] int gameVersionId
    )
    {
        return listWorkshopTagsUseCase.Execute(gameVersionId);
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromServices] CreateWorkshopTagUseCase createWorkshopTagUseCase,
        [FromHeader(Name = DofusHeaders.GameVersionId), BindRequired] int gameVersionId,
        WorkshopTagRequest request
    )
    {
        var tag = await createWorkshopTagUseCase.Execute(new CreateWorkshopTagCommand(gameVersionId, request.Name, request.Color));

        return StatusCode(StatusCodes.Status201Created, tag);
    }

    [HttpPatch("{tagId:long}")]
    public Task<WorkshopTagView> Update(
        [FromServices] UpdateWorkshopTagUseCase updateWorkshopTagUseCase,
        [FromRoute] long tagId,
        WorkshopTagRequest request
    )
    {
        return updateWorkshopTagUseCase.Execute(new UpdateWorkshopTagCommand(tagId, request.Name, request.Color));
    }

    [HttpDelete("{tagId:long}")]
    public async Task<IActionResult> Delete(
        [FromServices] DeleteWorkshopTagUseCase deleteWorkshopTagUseCase,
        [FromRoute] long tagId
    )
    {
        await deleteWorkshopTagUseCase.Execute(tagId);

        return NoContent();
    }

    public sealed record WorkshopTagRequest(string? Name, string? Color);
}

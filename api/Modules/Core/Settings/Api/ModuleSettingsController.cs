using System.ComponentModel.DataAnnotations;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc;
using Tools.Api.Modules.Core.Settings.Application.Usecases;
using Tools.Api.Modules.Core.Settings.Application.Views;

namespace Tools.Api.Modules.Core.Settings.Api;

[ApiController]
[Route("settings/modules/{moduleCode}")]
public class ModuleSettingsController : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<ModuleSettingView>> Get(
        [FromServices] GetModuleSettingsUseCase getModuleSettingsUseCase,
        [FromRoute] string moduleCode
    )
    {
        return getModuleSettingsUseCase.Execute(moduleCode);
    }

    [HttpPut]
    public async Task<IActionResult> Update(
        [FromServices] UpdateModuleSettingsUseCase updateModuleSettingsUseCase,
        [FromRoute] string moduleCode,
        UpdateModuleSettingsRequest request
    )
    {
        await updateModuleSettingsUseCase.Execute(moduleCode, request.Values);

        return NoContent();
    }
}

// Valeurs par code de paramètre ; un paramètre absent ne change pas.
public sealed record UpdateModuleSettingsRequest([Required] Dictionary<string, JsonNode?> Values);

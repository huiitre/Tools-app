using Microsoft.AspNetCore.Mvc;
using Tools.Api.Modules.Core.Mail.Application.Usecases;
using Tools.Api.Modules.Core.Mail.Application;

namespace Tools.Api.IntegrationTests.Fakes;

// Route de test uniquement : aucune route réelle ne déclare encore `{apiKey}`. Elle mène au même
// use case que POST /mail (scope core.mail:send), avec la clé présentée dans le chemin.
[ApiController]
[Route("tests/keys/{apiKey}/mail")]
public sealed class ApiKeyInPathController : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Send([FromServices] SendMailUseCase sendMailUseCase)
    {
        await sendMailUseCase.Execute(new SendMailCommand(["user@example.com"], "Rapport", "Corps.", null, null));
        return NoContent();
    }
}

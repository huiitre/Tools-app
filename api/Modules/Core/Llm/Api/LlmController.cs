using Microsoft.AspNetCore.Mvc;
using Tools.Api.Modules.Core.Llm.Application.Usecases;
using Tools.Api.Modules.Core.Llm.Application.Views;

namespace Tools.Api.Modules.Core.Llm.Api;

// Point d'entrée IA compatible OpenAI, ouvert à tout client muni d'une clé d'API (scope
// core.llm:chat). Un client y pointe son « URL de base » : `.../llm/v1`.
//
// Chaque action accepte deux formes d'adresse : la clé en en-tête (X-Api-Key ou Bearer), ou la clé
// dans le chemin (`.../llm/{apiKey}/v1`) pour les clients qui ne peuvent envoyer aucun en-tête.
// La lecture de la clé et son masquage dans les journaux sont faits une seule fois, par le schéma
// ApiKey (PresentedApiKey, LoggableRequestPath) : rien ici ne la manipule.
//
// Le corps est relayé tel quel, sans liaison JSON : les messages, outils et appels d'outils doivent
// arriver intacts à la passerelle, quel que soit le client.
[ApiController]
[Route("llm")]
public sealed class LlmController : ControllerBase
{
    [HttpPost("v1/chat/completions")]
    [HttpPost("{apiKey}/v1/chat/completions")]
    public async Task<IActionResult> ChatCompletions(
        [FromServices] ForwardChatCompletionUseCase forwardChatCompletionUseCase)
    {
        using var reader = new StreamReader(Request.Body);
        var body = await reader.ReadToEndAsync();

        return Relayed(await forwardChatCompletionUseCase.Execute(body));
    }

    [HttpGet("v1/models")]
    [HttpGet("{apiKey}/v1/models")]
    public async Task<IActionResult> Models(
        [FromServices] ListLlmModelsUseCase listLlmModelsUseCase)
    {
        return Relayed(await listLlmModelsUseCase.Execute());
    }

    // Statut, type et corps de la passerelle, sans réinterprétation : un 429 ou un 400 de LiteLLM
    // doit arriver au client sous la forme qu'il sait lire.
    private static ContentResult Relayed(LlmRelayResponse response) => new()
    {
        StatusCode = response.StatusCode,
        ContentType = response.ContentType,
        Content = response.Body
    };
}

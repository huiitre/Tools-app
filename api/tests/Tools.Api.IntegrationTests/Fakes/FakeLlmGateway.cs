using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Llm.Application.Ports;
using Tools.Api.Modules.Core.Llm.Application.Views;

namespace Tools.Api.IntegrationTests.Fakes;

// Passerelle sans réseau : rend la réponse préparée par le test et garde le dernier corps reçu.
public sealed class FakeLlmGateway : ILlmGateway
{
    public bool Unavailable { get; set; }
    public LlmRelayResponse NextResponse { get; set; } = Ok;
    public string? LastRequestBody { get; private set; }

    public static LlmRelayResponse Ok => new(200, "application/json", """{"object":"chat.completion"}""");

    public void Reset()
    {
        Unavailable = false;
        NextResponse = Ok;
        LastRequestBody = null;
    }

    public Task<LlmRelayResponse> ForwardChatCompletionAsync(string requestBody)
    {
        LastRequestBody = requestBody;
        return Respond();
    }

    public Task<LlmRelayResponse> ListModelsAsync() => Respond();

    private Task<LlmRelayResponse> Respond() => Unavailable
        ? throw AppException.Unavailable("LLM_UNAVAILABLE", "La passerelle IA est injoignable.")
        : Task.FromResult(NextResponse);
}

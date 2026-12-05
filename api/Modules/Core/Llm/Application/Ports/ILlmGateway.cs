using Tools.Api.Modules.Core.Llm.Application.Views;

namespace Tools.Api.Modules.Core.Llm.Application.Ports;

// Passerelle compatible OpenAI (LiteLLM sur le NAS, LM Studio en dev). Le corps est opaque : le
// module relaie, il ne modélise pas le format OpenAI. Une passerelle injoignable lève une
// AppException (502), une réponse en erreur est rendue comme les autres.
public interface ILlmGateway
{
    Task<LlmRelayResponse> ForwardChatCompletionAsync(string requestBody);
    Task<LlmRelayResponse> ListModelsAsync();
}

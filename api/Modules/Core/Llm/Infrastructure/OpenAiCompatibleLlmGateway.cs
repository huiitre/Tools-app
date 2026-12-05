using System.Text;
using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Llm.Application.Ports;
using Tools.Api.Modules.Core.Llm.Application.Views;

namespace Tools.Api.Modules.Core.Llm.Infrastructure;

// Toute passerelle qui parle le format OpenAI : LiteLLM sur le NAS, LM Studio en dev. Rien ici n'est
// propre à LiteLLM ; changer de passerelle, c'est changer Llm:BaseUrl.
//
// Le client HTTP est configuré par LlmModule (adresse de base, clé de la passerelle, délai). Les
// réponses en erreur (429, 400…) sont rendues comme les autres : seule une passerelle injoignable
// ou trop lente devient une erreur de l'API.
public sealed class OpenAiCompatibleLlmGateway(HttpClient httpClient) : ILlmGateway
{
    private const string JsonContentType = "application/json";

    public Task<LlmRelayResponse> ForwardChatCompletionAsync(string requestBody) =>
        Send(() => httpClient.PostAsync(
            "chat/completions", new StringContent(requestBody, Encoding.UTF8, JsonContentType)));

    public Task<LlmRelayResponse> ListModelsAsync() =>
        Send(() => httpClient.GetAsync("models"));

    private static async Task<LlmRelayResponse> Send(Func<Task<HttpResponseMessage>> call)
    {
        HttpResponseMessage response;
        try
        {
            response = await call();
        }
        catch (HttpRequestException ex)
        {
            throw AppException.Unavailable(
                "LLM_UNAVAILABLE",
                $"La passerelle IA est injoignable : {ex.Message}");
        }
        catch (TaskCanceledException ex)
        {
            throw AppException.Unavailable(
                "LLM_TIMEOUT",
                $"La passerelle IA n'a pas répondu à temps : {ex.Message}");
        }

        using (response)
        {
            var body = await response.Content.ReadAsStringAsync();
            var contentType = response.Content.Headers.ContentType?.ToString() ?? JsonContentType;

            return new LlmRelayResponse((int)response.StatusCode, contentType, body);
        }
    }
}

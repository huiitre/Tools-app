namespace Tools.Api.Modules.Core.Llm.Application.Views;

// Réponse de la passerelle, rendue au client telle quelle : un 429 ou un 400 de LiteLLM garde son
// statut et son corps, que les clients compatibles OpenAI savent lire.
public sealed record LlmRelayResponse(int StatusCode, string ContentType, string Body);

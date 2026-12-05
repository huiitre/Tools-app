using Tools.Api.Modules.Core.Llm.Application.Ports;
using Tools.Api.Modules.Core.Llm.Application.Views;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;

namespace Tools.Api.Modules.Core.Llm.Application.Usecases;

// Relaie une demande de complétion (messages, outils…) vers la passerelle.
// Ouvert aux clés portant core.llm:chat ; côté utilisateur, réservé au propriétaire du site
// (décision du 2026-12-05, en attendant une règle « clé seulement »).
public sealed class ForwardChatCompletionUseCase(UseCaseAuthorizer authorizer, ILlmGateway gateway)
    : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.Owner;
    protected override ApiKeyScope? RequiredScope => ApiKeyScope.CoreLlmChat;

    public Task<LlmRelayResponse> Execute(string requestBody)
    {
        return gateway.ForwardChatCompletionAsync(requestBody);
    }
}

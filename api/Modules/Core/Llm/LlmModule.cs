using System.Net.Http.Headers;
using Microsoft.Extensions.Options;
using Tools.Api.Modules.Core.Llm.Application.Ports;
using Tools.Api.Modules.Core.Llm.Application.Usecases;
using Tools.Api.Modules.Core.Llm.Infrastructure;

namespace Tools.Api.Modules.Core.Llm;

// Point d'entrée IA de la plateforme : relaie les appels compatibles OpenAI vers la passerelle du
// NAS (LiteLLM), qui détient les clés des fournisseurs et bascule de l'un à l'autre. Tools ne
// connaît aucun fournisseur : seulement qui a le droit d'appeler (clé d'API, scope core.llm:chat).
public static class LlmModule
{
    public static IHostApplicationBuilder AddLlmModule(this IHostApplicationBuilder builder)
    {
        var section = builder.Configuration.GetSection(LlmOptions.SectionName);
        builder.Services.Configure<LlmOptions>(section);

        // LiteLLM refuse tout appel sans sa clé : en production, son absence est une erreur de
        // déploiement, pas un mode dégradé.
        if (builder.Environment.IsProduction() && string.IsNullOrWhiteSpace(section["ApiKey"]))
        {
            throw new InvalidOperationException(
                "La variable Llm__ApiKey (clé de la passerelle LiteLLM) doit être renseignée en production.");
        }

        // La passerelle est choisie ici : en changer ne touche ni les use cases ni le contrôleur.
        builder.Services.AddHttpClient<ILlmGateway, OpenAiCompatibleLlmGateway>((services, client) =>
        {
            var options = services.GetRequiredService<IOptions<LlmOptions>>().Value;
            client.BaseAddress = new Uri($"{options.BaseUrl.TrimEnd('/')}/");
            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);

            if (!string.IsNullOrWhiteSpace(options.ApiKey))
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiKey);
            }
        });

        builder.Services.AddScoped<ForwardChatCompletionUseCase>();
        builder.Services.AddScoped<ListLlmModelsUseCase>();

        return builder;
    }
}

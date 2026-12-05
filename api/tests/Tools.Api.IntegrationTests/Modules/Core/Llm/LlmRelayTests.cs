using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Tools.Api.IntegrationTests.Fakes;
using Tools.Api.IntegrationTests.Fixtures;
using Tools.Api.Modules.Core.Llm.Application.Views;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Core.Security.Infrastructure;
using Xunit;

namespace Tools.Api.IntegrationTests.Modules.Core.Llm;

// Relais compatible OpenAI : une clé core.llm:chat (en-tête, Bearer ou chemin) ou le propriétaire ;
// corps et réponses de la passerelle passent tels quels.
public sealed class LlmRelayTests : IClassFixture<ApiWebApplicationFactory>
{
    private const string ChatBody =
        """{"model":"qualite","messages":[{"role":"user","content":"Bonjour"}],"tools":[{"type":"function","function":{"name":"f"}}]}""";

    private readonly ApiWebApplicationFactory factory;

    public LlmRelayTests(ApiWebApplicationFactory factory)
    {
        this.factory = factory;
        Gateway.Reset();
        factory.ApiKeys.Reset();
        factory.AppLogs.Reset();
    }

    private FakeLlmGateway Gateway => factory.Services.GetRequiredService<FakeLlmGateway>();

    private static StringContent Json(string body) => new(body, Encoding.UTF8, "application/json");

    private static async Task<string?> ErrorCode(HttpResponseMessage response)
    {
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.TryGetProperty("code", out var code) ? code.GetString() : null;
    }

    [Fact]
    public async Task A_key_in_the_header_relays_the_body_untouched()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(ApiKeyAuthenticationDefaults.HeaderName, factory.ApiKeys.Add([ApiKeyScope.CoreLlmChat]));

        using var response = await client.PostAsync("/llm/v1/chat/completions", Json(ChatBody));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(ChatBody, Gateway.LastRequestBody);
        Assert.Equal("""{"object":"chat.completion"}""", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task A_key_as_bearer_lists_the_models()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", factory.ApiKeys.Add([ApiKeyScope.CoreLlmChat]));

        using var response = await client.GetAsync("/llm/v1/models");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task A_key_in_the_path_relays_and_is_masked()
    {
        var key = factory.ApiKeys.Add([ApiKeyScope.CoreLlmChat]);

        using var chat = await factory.CreateClient().PostAsync($"/llm/{key}/v1/chat/completions", Json(ChatBody));
        using var models = await factory.CreateClient().GetAsync($"/llm/{key}/v1/models");

        Assert.Equal(HttpStatusCode.OK, chat.StatusCode);
        Assert.Equal(HttpStatusCode.OK, models.StatusCode);
        Assert.Equal(ChatBody, Gateway.LastRequestBody);
        Assert.All(factory.AppLogs.Entries, entry => Assert.DoesNotContain(key, entry.Metadata));
    }

    [Fact]
    public async Task A_key_without_the_scope_is_forbidden()
    {
        var key = factory.ApiKeys.Add([ApiKeyScope.CoreMailSend]);

        using var response = await factory.CreateClient().PostAsync($"/llm/{key}/v1/chat/completions", Json(ChatBody));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("INSUFFICIENT_SCOPE", await ErrorCode(response));
        Assert.Null(Gateway.LastRequestBody);
    }

    [Theory]
    [InlineData("OWNER", HttpStatusCode.OK)]
    [InlineData("ADMIN", HttpStatusCode.Forbidden)]
    [InlineData("USER", HttpStatusCode.Forbidden)]
    public async Task Without_a_key_only_the_owner_passes(string role, HttpStatusCode expected)
    {
        using var response = await factory.CreateClientWithRole(role).PostAsync("/llm/v1/chat/completions", Json(ChatBody));

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task An_anonymous_call_is_unauthorized()
    {
        using var response = await factory.CreateClient().PostAsync("/llm/v1/chat/completions", Json(ChatBody));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Null(Gateway.LastRequestBody);
    }

    // Un 429 de la passerelle (quotas épuisés) arrive au client tel quel, statut et corps.
    [Fact]
    public async Task A_gateway_error_is_relayed_as_is()
    {
        const string quota = """{"error":{"message":"Rate limit","type":"rate_limit_error"}}""";
        Gateway.NextResponse = new LlmRelayResponse(429, "application/json", quota);

        using var response = await factory.CreateClientWithRole("OWNER").PostAsync("/llm/v1/chat/completions", Json(ChatBody));

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Equal(quota, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task An_unreachable_gateway_is_a_503()
    {
        Gateway.Unavailable = true;

        using var response = await factory.CreateClientWithRole("OWNER").GetAsync("/llm/v1/models");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("LLM_UNAVAILABLE", await ErrorCode(response));
    }
}

using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Tools.Api.IntegrationTests.Fakes;
using Tools.Api.IntegrationTests.Fixtures;
using Tools.Api.Modules.Core.GameServers.Application.Dto.Games;
using Tools.Api.Modules.Core.GameServers.Application.Dto.Sync;
using Tools.Api.Modules.Core.GameServers.Application.Ports.Games;
using Tools.Api.Modules.Core.Realtime.Application;
using Tools.Api.Modules.Core.Realtime.Application.Ports;
using Tools.Api.Modules.Core.Security.Domain;
using Xunit;

namespace Tools.Api.IntegrationTests.Modules.Core.GameServers;

// Après une action d'administration, l'état du serveur est relu et diffusé sans attendre le poll périodique.
public sealed class GameServerActionRefreshTests : IClassFixture<ApiWebApplicationFactory>, IDisposable
{
    private readonly WebApplicationFactory<Program> host;
    private readonly HttpClient admin;
    private readonly ActionableProvider provider = new();
    private readonly BroadcastRecorder broadcasts = new();

    public GameServerActionRefreshTests(ApiWebApplicationFactory factory)
    {
        host = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<IGameServerProvider>(provider);
            services.RemoveAll<IRealtimePublisher>();
            services.AddSingleton<IRealtimePublisher>(broadcasts);
            services.RemoveAll<IGameServerRawCommandHistoryRepository>();
            services.AddSingleton<IGameServerRawCommandHistoryRepository>(new EmptyHistory());
        }));
        admin = host.CreateClient();
        admin.DefaultRequestHeaders.Authorization = factory.CreateClientWithRole("ADMIN").DefaultRequestHeaders.Authorization;
    }

    private InMemoryGameServerRepository Servers => host.Services.GetRequiredService<InMemoryGameServerRepository>();

    [Theory]
    [InlineData("actions/kick", 0)]
    [InlineData("actions/kick", 1)]
    [InlineData("raw-command", 0)]
    public async Task The_server_is_polled_and_broadcast_right_after_the_action(string route, int delaySeconds)
    {
        await Servers.UpsertAsync(new GameServerSyncEntry(
            "actionable", ActionableProvider.Code, "SOURCE_RCON", "Actionable", null, "172.19.0.9", 1, "{}",
            null, null, false, true, "games.huiitre.fr", 1, [], null, null));

        object body = route == "raw-command" ? new { command = "list" } : new { delaySeconds };
        using var response = await admin.PostAsJsonAsync($"/gameservers/actionable/{route}", body);

        Assert.True(response.IsSuccessStatusCode, response.StatusCode.ToString());
        Assert.Equal("Core.GameServersLiveUpdated", await broadcasts.First.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Equal(1, provider.Executed);
        // 7 joueurs : lus après l'action, jamais avant.
        Assert.Equal(7, Assert.Single(Servers.Statuses).Value.NumPlayers);
    }

    public void Dispose()
    {
        admin.Dispose();
        host.Dispose();
    }

    private sealed class ActionableProvider : IGameServerProvider, IGameServerDashboard, IGameServerActions, IGameServerRawCommand
    {
        public const string Code = "ACTIONABLE";
        public int Executed { get; private set; }
        public string GameCode => Code;
        public IReadOnlyList<GameServerActionDefinition> Actions =>
            [new("kick", "Expulser", "mdi-account-remove", RoleCode.Admin, false, [], SupportsDelay: true)];

        public Task ExecuteAsync(
            GameServerTarget target, string actionCode, IReadOnlyDictionary<string, string> parameters, CancellationToken cancellationToken)
        {
            Executed++;
            return Task.CompletedTask;
        }

        public Task<string?> ExecuteRawCommandAsync(GameServerTarget target, string command, CancellationToken cancellationToken)
        {
            Executed++;
            return Task.FromResult<string?>("ok");
        }

        public Task<GameServerStatus> FetchStatusAsync(GameServerTarget target, CancellationToken cancellationToken) =>
            Task.FromResult(new GameServerStatus(true, null, null));

        public Task<GameServerDetailsView> FetchDetailsAsync(GameServerTarget target, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<GameServerLiveView> FetchLiveAsync(GameServerTarget target, CancellationToken cancellationToken) =>
            Task.FromResult(new GameServerLiveView(Executed == 0 ? 0 : 7, 12, null, null, null, null, null, null, [], [], [], []));
    }

    private sealed class BroadcastRecorder : IRealtimePublisher
    {
        private readonly TaskCompletionSource<string> first = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Task<string> First => first.Task;

        public Task PublishAsync(IReadOnlyCollection<long> userIds, string eventType, object payload) => Task.CompletedTask;

        public Task PublishToAllAsync(string eventType, object payload)
        {
            first.TrySetResult(eventType);
            return Task.CompletedTask;
        }

        public Task PublishToTopicAsync(RealtimeTopic topic, string eventType, object payload) => Task.CompletedTask;
    }

    private sealed class EmptyHistory : IGameServerRawCommandHistoryRepository
    {
        public Task InsertAsync(long gameServerId, long userId, string command, string? answer) => Task.CompletedTask;

        public Task<IReadOnlyList<GameServerRawCommandHistoryEntry>> FindRecentAsync(long gameServerId, int limit) =>
            Task.FromResult<IReadOnlyList<GameServerRawCommandHistoryEntry>>([]);
    }
}

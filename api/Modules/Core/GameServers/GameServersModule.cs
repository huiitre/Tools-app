using Tools.Api.Modules.Core.GameServers.Application.Ports.Games;
using Tools.Api.Modules.Core.GameServers.Application.Ports.Listing;
using Tools.Api.Modules.Core.GameServers.Application.Ports.Polling;
using Tools.Api.Modules.Core.GameServers.Application.Ports.Sync;
using Tools.Api.Modules.Core.GameServers.Application.Usecases;
using Tools.Api.Modules.Core.GameServers.Infrastructure;
using Tools.Api.Modules.Core.GameServers.Infrastructure.Games;
using Tools.Api.Modules.Core.GameServers.Infrastructure.Persistence;
using Tools.Api.Modules.Core.GameServers.Infrastructure.Polling;
using Tools.Api.Modules.Core.GameServers.Infrastructure.Scheduling;
using Tools.Api.Modules.Core.GameServers.Infrastructure.Clients;
using Tools.Api.Modules.Core.GameServers.Infrastructure.Sync;
using Tools.Api.Modules.Core.Common.Infrastructure;
using Tools.Api.Modules.Core.GameServers.Application.Services;
using Microsoft.Extensions.Options;

namespace Tools.Api.Modules.Core.GameServers;

// Composition du flux de manifest et du poll de statut. Les adapters sont choisis uniquement par
// protocol_type, jamais par gameCode.
public static class GameServersModule
{
    public static IHostApplicationBuilder AddGameServersModule(this IHostApplicationBuilder builder)
    {
        builder.Services.Configure<GameServersOptions>(builder.Configuration.GetSection(GameServersOptions.SectionName));
        var hostOverride = builder.Configuration[$"{GameServersOptions.SectionName}:{nameof(GameServersOptions.HostOverride)}"];
        hostOverride = string.IsNullOrWhiteSpace(hostOverride) ? null : hostOverride;

        builder.Services.AddScoped<PostgresGameServerRepository>();
        builder.Services.AddScoped<IGameServerRepository>(services => services.GetRequiredService<PostgresGameServerRepository>());
        builder.Services.AddScoped<IGameServerPollingRepository>(services => hostOverride is null
            ? services.GetRequiredService<PostgresGameServerRepository>()
            : new HostOverridingGameServerPollingRepository(services.GetRequiredService<PostgresGameServerRepository>(), hostOverride));
        builder.Services.AddScoped<IGameServerDashboardRepository>(services => services.GetRequiredService<PostgresGameServerRepository>());
        builder.Services.AddScoped<IGameServerTargetRepository>(services => hostOverride is null
            ? services.GetRequiredService<PostgresGameServerRepository>()
            : new HostOverridingGameServerTargetRepository(services.GetRequiredService<PostgresGameServerRepository>(), hostOverride));
        builder.Services.AddScoped<IGameServerRawCommandHistoryRepository>(services => services.GetRequiredService<PostgresGameServerRepository>());
        builder.Services.AddSingleton<IGameServerAssetUrlBuilder, GameServerAssetUrlBuilder>();
        // Une seule instance pour toute l'appli : c'est elle que le poll (scoped, un par tick)
        // écrit et que n'importe quel lecteur (une future connexion WebSocket) doit relire sans
        // attendre le prochain tick.
        builder.Services.AddSingleton<IGameServerLiveStateStore, InMemoryGameServerLiveStateStore>();
        builder.Services.AddSingleton<IGameServerReopenRequestStore, InMemoryGameServerReopenRequestStore>();
        builder.Services.AddHttpClient<IGameServersManifestProvider, GameServersManifestProvider>((services, client) =>
        {
            var appOptions = services.GetRequiredService<IOptions<AppOptions>>().Value;
            client.BaseAddress = new Uri($"{appOptions.AssetsBaseUrl.TrimEnd('/')}/");
            client.Timeout = TimeSpan.FromSeconds(15);
        });
        builder.Services.AddHttpClient<ISteamAppDetailsProvider, SteamAppDetailsProvider>(client =>
        {
            client.BaseAddress = new Uri("https://store.steampowered.com/");
            client.Timeout = TimeSpan.FromSeconds(15);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Tools-GameServers/1.0");
        });

        // Un adapter par hébergeur de mods : le sync confie à chacun les URLs qu'il reconnaît.
        // CurseForge n'est enregistré qu'avec sa clé ; sans elle, ses mods restent sans icône.
        builder.Services.AddHttpClient<ModrinthIconResolver>(client =>
        {
            client.BaseAddress = new Uri("https://api.modrinth.com/");
            client.Timeout = TimeSpan.FromSeconds(15);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Tools-GameServers/1.0");
        });
        builder.Services.AddTransient<IModIconResolver>(services => services.GetRequiredService<ModrinthIconResolver>());
        var curseForgeApiKey = builder.Configuration[$"{GameServersOptions.SectionName}:{nameof(GameServersOptions.CurseForgeApiKey)}"];
        if (!string.IsNullOrWhiteSpace(curseForgeApiKey))
        {
            builder.Services.AddHttpClient<CurseForgeIconResolver>(client =>
            {
                client.BaseAddress = new Uri("https://api.curseforge.com/");
                client.Timeout = TimeSpan.FromSeconds(15);
                client.DefaultRequestHeaders.Add("x-api-key", curseForgeApiKey);
            });
            builder.Services.AddTransient<IModIconResolver>(services => services.GetRequiredService<CurseForgeIconResolver>());
        }

        builder.Services.AddScoped<GameServersSyncUseCase>();

        // Un fichier par jeu, résolu par gameCode : le scheduler et le dashboard passent tous
        // deux par là. Un jeu absent d'ici n'est pas pollé ; un jeu qui n'implémente pas en plus
        // IGameServerDashboard n'a pas de dashboard. Les clients ci-dessous sont les briques de
        // transport qu'ils partagent, sans connaissance d'aucun jeu.
        builder.Services.AddSingleton<SteamA2sClient>();
        builder.Services.AddSingleton<HumanitzRconClient>();
        builder.Services.AddHttpClient<PalworldProvider>(client => client.Timeout = TimeSpan.FromSeconds(10));
        builder.Services.AddTransient<IGameServerProvider>(services => services.GetRequiredService<PalworldProvider>());
        builder.Services.AddSingleton<IGameServerProvider, ArkProvider>();
        builder.Services.AddSingleton<IGameServerProvider, RustProvider>();
        builder.Services.AddSingleton<IGameServerProvider, SevenDaysToDieProvider>();
        builder.Services.AddSingleton<IGameServerProvider, HumanitzProvider>();
        builder.Services.AddSingleton<IGameServerProvider, EnshroudedProvider>();
        // DOCKER_API_HOST absent : l'appli démarre quand même, seul le redémarrage échoue.
        var dockerApiHost = builder.Configuration["DOCKER_API_HOST"];
        builder.Services.AddHttpClient<DockerContainerClient>(client =>
        {
            if (!string.IsNullOrWhiteSpace(dockerApiHost))
            {
                client.BaseAddress = new Uri($"{dockerApiHost.TrimEnd('/')}/");
            }

            client.Timeout = DockerContainerClient.StopTimeout + TimeSpan.FromSeconds(30);
        });
        builder.Services.AddTransient<IGameServerProvider, CobblemonProvider>();

        // Singleton exposé à la fois comme IHostedService (démarré avec l'appli, jamais désactivé
        // — GetGameServerDashboardUseCase en dépend via son port, contrairement au poll ci-dessous
        // qui n'a aucun appelant direct) et comme IGameServerActionCountdownService (le port que ce
        // use case appelle). Les deux enregistrements ci-dessous résolvent la même instance.
        builder.Services.AddSingleton<GameServerActionCountdownService>();
        builder.Services.AddSingleton<IGameServerActionCountdownService>(
            services => services.GetRequiredService<GameServerActionCountdownService>());
        builder.Services.AddHostedService(services => services.GetRequiredService<GameServerActionCountdownService>());

        builder.Services.AddScoped<GameServerPoller>();
        builder.Services.AddScoped<PollGameServersUseCase>();
        builder.Services.AddScoped<GetGameServersUseCase>();
        builder.Services.AddScoped<GetGameServersLiveStateUseCase>();
        builder.Services.AddScoped<GetGameServerDashboardUseCase>();
        builder.Services.AddScoped<GetGameServerModsUseCase>();
        builder.Services.AddScoped<RequestGameServerReopenUseCase>();

        // Les tests n'ont jamais de poll de fond. En dev il ne tourne que si un hôte de
        // substitution est configuré : sans lui les cibles sont des IP docker injoignables depuis
        // le poste, et chaque passage écraserait les statuts clonés par des « hors ligne ».
        var pollingSwitch = builder.Configuration.GetValue(
            $"{GameServersOptions.SectionName}:{nameof(GameServersOptions.PollingEnabled)}", defaultValue: true);
        var pollingEnabled = pollingSwitch
                             && !builder.Environment.IsEnvironment("Testing")
                             && (!builder.Environment.IsDevelopment() || hostOverride is not null);
        if (pollingEnabled)
        {
            builder.Services.AddHostedService<GameServersPollingService>();
        }

        return builder;
    }
}

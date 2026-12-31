using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Tools.Api.Modules.Core.Auth.Infrastructure.Jwt;
using Tools.Api.Modules.Core.Auth.Application.Ports.Registration;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Tools.Api.IntegrationTests.Fakes;
using Tools.Api.Modules.Core.Auth.Application.Ports;
using Tools.Api.Modules.Core.ApiKeys.Application.Ports;
using Tools.Api.Modules.Core.AppLogs.Application.Ports;
using Tools.Api.Modules.Core.Auth.Application.Services;
using Tools.Api.Modules.Core.Auth.Domain;
using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Core.Mail.Application.Ports;
using Tools.Api.Modules.Core.Auth.Application.Ports.Password;
using Tools.Api.Modules.Core.Access.Application.Ports;
using Tools.Api.Modules.Core.Admin.Application.Ports;
using Tools.Api.Modules.Core.Notifications.Application.Ports;
using Tools.Api.Modules.Core.Realtime.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Ports;
using Tools.Api.Modules.Core.Settings.Application.Ports;
using Tools.Api.Modules.Core.Users.Application;
using Tools.Api.Modules.Core.GameServers.Application.Ports.Games;
using Tools.Api.Modules.Core.GameServers.Application.Ports.Listing;
using Tools.Api.Modules.Core.GameServers.Application.Ports.Games;
using Tools.Api.Modules.Core.GameServers.Application.Ports.Polling;
using Tools.Api.Modules.Core.GameServers.Application.Ports.Sync;
using Tools.Api.Modules.Riot.Valorant.Application.Catalog.Ports;
using Tools.Api.Modules.Riot.Valorant.Application.Core.Ports;
using Tools.Api.Modules.Temtem.Creatures.Application.Ports;
using Tools.Api.Modules.Temtem.Teams.Application.Ports;
using Tools.Api.Modules.Temtem.Types.Application.Ports;
using Tools.Api.Modules.Dofus.Breeds.Application.Ports;
using Tools.Api.Modules.Dofus.Catalogue.Application.Ports;
using Tools.Api.Modules.Dofus.Game.Application.Ports;
using Tools.Api.Modules.Dofus.Items.Application.Ports;
using Tools.Api.Modules.Dofus.ItemTypes.Application.Ports;
using Tools.Api.Modules.Dofus.Jobs.Application.Ports;
using Tools.Api.Modules.Dofus.Almanax.Application.Ports;
using Tools.Api.Modules.Dofus.Workshops.Application.Ports;
using Tools.Api.Modules.Health.Meals.Application.Ports;
using Tools.Api.Modules.Health.WeightLogs.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Exobiology.Application.Ports;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Markets.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Powerplay.Application.Ports;
using Tools.Api.Modules.EliteDangerous.SpanshImports.Application.Ports;
using Tools.Api.Modules.Todolists.Application.Ports;
using Tools.Api.Modules.Translation.Application.Ports;
using Tools.Api.Modules.Core.Llm.Application.Ports;

namespace Tools.Api.IntegrationTests.Fixtures;

public sealed class ApiWebApplicationFactory : WebApplicationFactory<Program>
{
    // Secrets de test uniquement : aucun lien avec les environnements réels.
    public const string TestJwtSecret = "integration-tests-secret-key-0123456789";
    public const string TestInternalToken = "integration-tests-internal-token-0123456789";
    public const string TestEncryptionKey = "MDEyMzQ1Njc4OWFiY2RlZjAxMjM0NTY3ODlhYmNkZWY=";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Postgres"] =
                    "Host=127.0.0.1;Port=5432;Database=tests;Username=tests;Password=tests",
                ["JWT_SECRET"] = TestJwtSecret,
                ["INTERNAL_API_TOKEN"] = TestInternalToken,
                // Clé AES-256 de test : sans elle, le chiffrement des jetons Valorant refuse de
                // se construire et tout le module Riot devient irrésolvable.
                ["Riot:EncryptionMasterKey"] = TestEncryptionKey,
                // Aucun test ne se connecte au vrai EDDN, même si la configuration locale du poste l'active.
                ["EliteDangerous:Eddn:Enabled"] = "false"
            });
        });
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IMailSender>();
            services.AddSingleton<RecordingMailSender>();
            services.AddSingleton<IMailSender>(provider => provider.GetRequiredService<RecordingMailSender>());

            // Les flux de mot de passe sont testés sans PostgreSQL.
            services.AddSingleton<InMemoryAuthStore>();
            services.RemoveAll<IAuthRepository>();
            services.AddScoped<IAuthRepository, InMemoryAuthRepository>();
            services.RemoveAll<IUserAuthProviderRepository>();
            services.AddScoped<IUserAuthProviderRepository, InMemoryUserAuthProviderRepository>();
            services.RemoveAll<IUserCredentialsRepository>();
            services.AddScoped<IUserCredentialsRepository, InMemoryUserCredentialsRepository>();
            services.RemoveAll<IPasswordResetRepository>();
            services.AddScoped<IPasswordResetRepository, InMemoryPasswordResetRepository>();
            services.RemoveAll<IRegistrationRepository>();
            services.AddScoped<IRegistrationRepository, InMemoryRegistrationRepository>();
            services.RemoveAll<IEmailVerificationRepository>();
            services.AddScoped<IEmailVerificationRepository, InMemoryEmailVerificationRepository>();
            services.RemoveAll<ITransactionManager>();
            services.AddScoped<ITransactionManager, NoOpTransactionManager>();

            services.RemoveAll<IAppLogRepository>();
            services.AddSingleton<RecordingAppLogRepository>();
            services.AddSingleton<IAppLogRepository>(
                provider => provider.GetRequiredService<RecordingAppLogRepository>());

            // Singleton : un test pose une valeur globale puis appelle une route, et les deux
            // doivent voir le même contenu. En Scoped, la valeur posée disparaîtrait avec le
            // scope du test. `SettingReader`, lui, reste Scoped — son cache ne doit pas survivre
            // d'une requête à l'autre.
            services.RemoveAll<ISettingValueRepository>();
            services.AddSingleton<InMemorySettingValueRepository>();
            services.AddSingleton<ISettingValueRepository>(
                provider => provider.GetRequiredService<InMemorySettingValueRepository>());

            services.RemoveAll<ISpanshImportRepository>();
            services.AddSingleton<ISpanshImportRepository, InMemorySpanshImportRepository>();
            services.RemoveAll<IStationOfferRepository>();
            services.AddSingleton<IStationOfferRepository, FakeStationOfferRepository>();
            services.RemoveAll<IPowerplaySearchRepository>();
            services.AddSingleton<IPowerplaySearchRepository, FakePowerplaySearchRepository>();
            services.RemoveAll<IPopulatedGalaxySource>();
            services.AddSingleton<IPopulatedGalaxySource, EndlessGalaxySource>();

            services.RemoveAll<IGameServerRepository>();
            services.AddSingleton<InMemoryGameServerRepository>();
            services.AddSingleton<IGameServerRepository>(provider => provider.GetRequiredService<InMemoryGameServerRepository>());
            services.RemoveAll<IGameServerPollingRepository>();
            services.AddSingleton<IGameServerPollingRepository>(provider => provider.GetRequiredService<InMemoryGameServerRepository>());
            services.RemoveAll<IGameServerDashboardRepository>();
            services.AddSingleton<IGameServerDashboardRepository>(provider => provider.GetRequiredService<InMemoryGameServerRepository>());
            services.RemoveAll<IGameServerTargetRepository>();
            services.AddSingleton<IGameServerTargetRepository>(provider => provider.GetRequiredService<InMemoryGameServerRepository>());
            // Le fake se substitue à tous les providers de jeu : aucun test n'ouvre de connexion
            // vers un vrai serveur. Il répond pour le gameCode que le test lui donne.
            services.RemoveAll<IGameServerProvider>();
            services.AddSingleton<FakeGameServerProvider>();
            services.AddSingleton<IGameServerProvider>(provider => provider.GetRequiredService<FakeGameServerProvider>());
            services.AddSingleton<FakeGameServerDashboardProvider>();
            services.AddSingleton<IGameServerProvider>(provider => provider.GetRequiredService<FakeGameServerDashboardProvider>());
            services.RemoveAll<ISteamAppDetailsProvider>();
            services.AddSingleton<FakeSteamAppDetailsProvider>();
            services.AddSingleton<ISteamAppDetailsProvider>(provider => provider.GetRequiredService<FakeSteamAppDetailsProvider>());
            services.RemoveAll<IGameServersManifestProvider>();
            services.AddSingleton<FakeGameServersManifestProvider>();
            services.AddSingleton<IGameServersManifestProvider>(provider => provider.GetRequiredService<FakeGameServersManifestProvider>());
            // Aucun test n'interroge un vrai hébergeur de mods : le fake remplace Modrinth, et
            // CurseForge quand une clé présente sur le poste l'a fait enregistrer.
            services.RemoveAll<IModIconResolver>();
            services.AddSingleton<FakeModIconResolver>();
            services.AddSingleton<IModIconResolver>(provider => provider.GetRequiredService<FakeModIconResolver>());

            // L'administration est testée sans PostgreSQL : ces doubles sont des singletons
            // pour que le test puisse relire l'état laissé par la requête.
            services.RemoveAll<IRoleRepository>();
            services.AddSingleton<IRoleRepository, InMemoryRoleRepository>();
            services.RemoveAll<IUserRepository>();
            services.AddSingleton<InMemoryUserRepository>();
            services.AddSingleton<IUserRepository>(provider => provider.GetRequiredService<InMemoryUserRepository>());
            services.RemoveAll<IModuleRepository>();
            services.AddSingleton<IModuleRepository, InMemoryModuleRepository>();
            services.RemoveAll<IModuleMembershipRepository>();
            services.AddSingleton<InMemoryModuleMembershipRepository>();
            services.AddSingleton<IModuleMembershipRepository>(
                provider => provider.GetRequiredService<InMemoryModuleMembershipRepository>());
            services.RemoveAll<IAdminStatsRepository>();
            services.AddSingleton<IAdminStatsRepository, InMemoryAdminStatsRepository>();

            services.RemoveAll<INotificationRepository>();
            services.AddSingleton<InMemoryNotificationRepository>();
            services.AddSingleton<INotificationRepository>(
                provider => provider.GetRequiredService<InMemoryNotificationRepository>());

            services.RemoveAll<IRealtimePublisher>();
            services.AddSingleton<RecordingRealtimePublisher>();
            services.AddSingleton<IRealtimePublisher>(
                provider => provider.GetRequiredService<RecordingRealtimePublisher>());
            services.RemoveAll<IValorantBundleRepository>();
            services.AddSingleton<InMemoryValorantCatalogRepository>();
            services.AddSingleton<IValorantBundleRepository>(
                provider => provider.GetRequiredService<InMemoryValorantCatalogRepository>());
            services.RemoveAll<IValorantAuthRepository>();
            services.AddSingleton<InMemoryValorantAuthRepository>();
            services.AddSingleton<IValorantAuthRepository>(
                provider => provider.GetRequiredService<InMemoryValorantAuthRepository>());

            services.RemoveAll<ITemtemTypeRepository>();
            services.RemoveAll<ITemtemCreatureRepository>();
            services.AddSingleton<InMemoryTemtemCatalogueRepository>();
            services.AddSingleton<ITemtemTypeRepository>(
                provider => provider.GetRequiredService<InMemoryTemtemCatalogueRepository>());
            services.AddSingleton<ITemtemCreatureRepository>(
                provider => provider.GetRequiredService<InMemoryTemtemCatalogueRepository>());
            services.RemoveAll<ITemtemTeamRepository>();
            services.AddSingleton<ITemtemTeamRepository, InMemoryTemtemTeamRepository>();

            services.RemoveAll<IExobioHistoryRepository>();
            services.AddSingleton<IExobioHistoryRepository, InMemoryExobioHistoryRepository>();

            services.RemoveAll<IFleetCarrierRepository>();
            services.AddSingleton<IFleetCarrierRepository, InMemoryFleetCarrierRepository>();
            services.RemoveAll<ISystemPositionSource>();
            services.AddSingleton<ISystemPositionSource, FakeSystemPositionSource>();

            // Bases de la galaxie sans réseau, dans l'ordre de la composition réelle.
            services.RemoveAll<IKnownBodiesSource>();
            services.AddKeyedSingleton("spansh", new FakeKnownBodiesSource("spansh"));
            services.AddKeyedSingleton("edsm", new FakeKnownBodiesSource("edsm"));
            services.AddSingleton<IKnownBodiesSource>(provider => provider.GetRequiredKeyedService<FakeKnownBodiesSource>("spansh"));
            services.AddSingleton<IKnownBodiesSource>(provider => provider.GetRequiredKeyedService<FakeKnownBodiesSource>("edsm"));
            services.RemoveAll<IFootfallSource>();
            services.AddSingleton<FakeFootfallSource>();
            services.AddSingleton<IFootfallSource>(provider => provider.GetRequiredService<FakeFootfallSource>());

            services.RemoveAll<ITodolistRepository>();
            services.RemoveAll<ITodoRepository>();
            services.AddSingleton<InMemoryTodolistRepository>();
            services.AddSingleton<ITodolistRepository>(provider => provider.GetRequiredService<InMemoryTodolistRepository>());
            services.AddSingleton<ITodoRepository>(provider => provider.GetRequiredService<InMemoryTodolistRepository>());

            services.RemoveAll<IMealRepository>();
            services.AddSingleton<IMealRepository, InMemoryMealRepository>();
            services.RemoveAll<IWeightLogRepository>();
            services.AddSingleton<IWeightLogRepository, InMemoryWeightLogRepository>();

            services.RemoveAll<IGameRepository>();
            services.AddSingleton<IGameRepository, InMemoryDofusGameRepository>();
            services.RemoveAll<IItemTypeRepository>();
            services.RemoveAll<IItemRepository>();
            services.RemoveAll<IBreedRepository>();
            services.RemoveAll<IJobRepository>();
            services.AddSingleton<InMemoryDofusReferentialRepositories>();
            services.AddSingleton<IItemTypeRepository>(provider => provider.GetRequiredService<InMemoryDofusReferentialRepositories>());
            services.AddSingleton<IItemRepository>(provider => provider.GetRequiredService<InMemoryDofusReferentialRepositories>());
            services.AddSingleton<IBreedRepository>(provider => provider.GetRequiredService<InMemoryDofusReferentialRepositories>());
            services.AddSingleton<IJobRepository>(provider => provider.GetRequiredService<InMemoryDofusReferentialRepositories>());
            services.RemoveAll<ICatalogueRepository>();
            services.AddSingleton<InMemoryCatalogueRepository>();
            services.AddSingleton<ICatalogueRepository>(provider => provider.GetRequiredService<InMemoryCatalogueRepository>());
            services.RemoveAll<IWorkshopRepository>();
            services.RemoveAll<IWorkshopTagRepository>();
            services.RemoveAll<IWorkshopReader>();
            services.AddSingleton<InMemoryItemPriceRepository>();
            services.AddSingleton<IItemPriceRepository>(provider => provider.GetRequiredService<InMemoryItemPriceRepository>());
            services.AddSingleton<InMemoryAlmanaxRepositories>();
            services.AddSingleton<IAlmanaxReader>(provider => provider.GetRequiredService<InMemoryAlmanaxRepositories>());
            services.AddSingleton<IAlmanaxSubscriptionRepository>(provider => provider.GetRequiredService<InMemoryAlmanaxRepositories>());
            services.AddSingleton<InMemoryWorkshopRepositories>();
            services.AddSingleton<IWorkshopRepository>(provider => provider.GetRequiredService<InMemoryWorkshopRepositories>());
            services.AddSingleton<IWorkshopTagRepository>(provider => provider.GetRequiredService<InMemoryWorkshopRepositories>());
            services.AddSingleton<IWorkshopReader>(provider => provider.GetRequiredService<InMemoryWorkshopRepositories>());

            services.RemoveAll<ITranslationProvider>();
            services.AddSingleton<FakeTranslationProvider>();
            services.AddSingleton<ITranslationProvider>(provider => provider.GetRequiredService<FakeTranslationProvider>());

            services.RemoveAll<ILlmGateway>();
            services.AddSingleton<FakeLlmGateway>();
            services.AddSingleton<ILlmGateway>(provider => provider.GetRequiredService<FakeLlmGateway>());

            services.RemoveAll<IApiKeyRepository>();
            services.AddSingleton<InMemoryApiKeyRepository>();
            services.AddSingleton<IApiKeyRepository>(
                provider => provider.GetRequiredService<InMemoryApiKeyRepository>());

            // Routes de test (Fakes/ApiKeyInPathController) : l'application ne découvre que les
            // contrôleurs de son propre assembly.
            services.AddControllers().AddApplicationPart(typeof(ApiWebApplicationFactory).Assembly);

            services.RemoveAll<IRecipientResolver>();
            services.AddSingleton<InMemoryRecipientResolver>();
            services.AddSingleton<IRecipientResolver>(
                provider => provider.GetRequiredService<InMemoryRecipientResolver>());
        });
    }

    public InMemoryAuthStore Store => Services.GetRequiredService<InMemoryAuthStore>();
    public RecordingAppLogRepository AppLogs => Services.GetRequiredService<RecordingAppLogRepository>();
    public InMemoryApiKeyRepository ApiKeys => Services.GetRequiredService<InMemoryApiKeyRepository>();

    // Le token est produit par le vrai ITokenService : émission et lecture du rôle sont donc
    // testées ensemble, exactement comme en production.
    public HttpClient CreateClientWithRole(string? role) => CreateClientForUser(1, role);

    public HttpClient CreateClientForUser(long userId, string? role = null) =>
        CreateClientForUser(userId, new Dictionary<string, string>(), role);

    // Variante avec des rôles de module, sous la forme portée par le claim : un module associé
    // au rôle que l'utilisateur y détient.
    public HttpClient CreateClientForUser(
        long userId,
        IReadOnlyDictionary<string, string> moduleRoles,
        string? role = null)
    {
        var token = Services.GetRequiredService<ITokenService>().CreateAccessToken(
            new AuthUser(userId, "admin@example.com", true, "HUMAN"),
            role,
            moduleRoles);

        return ClientWithToken(token);
    }

    // Client porteur d'un jeton forgé de toutes pièces. Sert à éprouver les formes de claims
    // que l'API accepte encore en lecture sans plus jamais les émettre : un jeton émis avant
    // le passage au rôle unique reste valide le temps de sa durée de vie, et ne peut donc pas
    // être reproduit par ITokenService.
    public HttpClient CreateClientWithForgedClaims(long userId, params Claim[] claims)
    {
        var issuer = Services.GetRequiredService<IOptions<JwtOptions>>().Value.Issuer;
        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TestJwtSecret));

        Claim[] allClaims =
        [
            new("tokenType", "ACCESS"),
            new("isActive", "true", ClaimValueTypes.Boolean),
            new("userType", "HUMAN"),
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            .. claims
        ];

        var token = new JwtSecurityToken(
            issuer,
            null,
            allClaims,
            DateTime.UtcNow,
            DateTime.UtcNow.AddMinutes(5),
            new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256));

        return ClientWithToken(new JwtSecurityTokenHandler().WriteToken(token));
    }

    private HttpClient ClientWithToken(string token)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}

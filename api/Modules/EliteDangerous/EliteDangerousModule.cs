using Tools.Api.Modules.Core.Extractors.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Commanders.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Commanders.Application.Usecases;
using Tools.Api.Modules.EliteDangerous.Commanders.Infrastructure;
using Tools.Api.Modules.EliteDangerous.Extraction.Infrastructure;
using Tools.Api.Modules.EliteDangerous.Extraction.Infrastructure.Coriolis;
using Tools.Api.Modules.EliteDangerous.Extraction.Infrastructure.EdDiscovery;
using Tools.Api.Modules.EliteDangerous.Extraction.Infrastructure.EdEngineer;
using Tools.Api.Modules.EliteDangerous.Extraction.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Extraction.Infrastructure.FdevIds;
using Tools.Api.Modules.EliteDangerous.Eddn.Application;
using Tools.Api.Modules.EliteDangerous.Eddn.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Eddn.Application.Services;
using Tools.Api.Modules.EliteDangerous.Eddn.Application.Usecases;
using Tools.Api.Modules.EliteDangerous.Eddn.Infrastructure;
using Tools.Api.Modules.EliteDangerous.Engineering.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Engineering.Application.Services;
using Tools.Api.Modules.EliteDangerous.Engineering.Application.Usecases;
using Tools.Api.Modules.EliteDangerous.Engineering.Infrastructure;
using Tools.Api.Modules.EliteDangerous.Engineering.Infrastructure.Spansh;
using Tools.Api.Modules.EliteDangerous.Exobiology.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Exobiology.Application.Usecases;
using Tools.Api.Modules.EliteDangerous.Exobiology.Infrastructure;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Ports;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Services;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Usecases;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Infrastructure;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Infrastructure.Scheduling;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Infrastructure.Spansh;
using Tools.Api.Modules.EliteDangerous.Galaxy.Application;
using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Usecases;
using Tools.Api.Modules.EliteDangerous.Galaxy.Infrastructure;
using Tools.Api.Modules.EliteDangerous.GameTexts.Application.Ports;
using Tools.Api.Modules.EliteDangerous.GameTexts.Application.Usecases;
using Tools.Api.Modules.EliteDangerous.GameTexts.Infrastructure;
using Tools.Api.Modules.EliteDangerous.Itineraries.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Itineraries.Application.Usecases;
using Tools.Api.Modules.EliteDangerous.Itineraries.Infrastructure;
using Tools.Api.Modules.EliteDangerous.Itineraries.Infrastructure.Spansh;
using Microsoft.Extensions.Options;
using Tools.Api.Modules.Core.Common.Infrastructure;
using Tools.Api.Modules.EliteDangerous.Conflicts.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Conflicts.Application.Services;
using Tools.Api.Modules.EliteDangerous.Conflicts.Infrastructure;
using Tools.Api.Modules.EliteDangerous.Markets.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Markets.Application.Services;
using Tools.Api.Modules.EliteDangerous.Markets.Application.Usecases;
using Tools.Api.Modules.EliteDangerous.Markets.Infrastructure;
using Tools.Api.Modules.EliteDangerous.Outfitting.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Outfitting.Application.Services;
using Tools.Api.Modules.EliteDangerous.Outfitting.Application.Usecases;
using Tools.Api.Modules.EliteDangerous.Outfitting.Infrastructure;
using Tools.Api.Modules.EliteDangerous.Outfitting.Infrastructure.Spansh;
using Tools.Api.Modules.EliteDangerous.Powerplay.Application;
using Tools.Api.Modules.EliteDangerous.Powerplay.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Powerplay.Application.Services;
using Tools.Api.Modules.EliteDangerous.Powerplay.Application.Usecases;
using Tools.Api.Modules.EliteDangerous.Powerplay.Infrastructure;
using Tools.Api.Modules.EliteDangerous.Searches.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Searches.Application.Usecases;
using Tools.Api.Modules.EliteDangerous.Searches.Infrastructure;
using Tools.Api.Modules.EliteDangerous.Sync.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Sync.Application.Services;
using Tools.Api.Modules.EliteDangerous.Sync.Application.Usecases;
using Tools.Api.Modules.EliteDangerous.Sync.Infrastructure;
using Tools.Api.Modules.EliteDangerous.SpanshImports.Application;
using Tools.Api.Modules.EliteDangerous.SpanshImports.Application.Ports;
using Tools.Api.Modules.EliteDangerous.SpanshImports.Application.Services;
using Tools.Api.Modules.EliteDangerous.SpanshImports.Application.Usecases;
using Tools.Api.Modules.EliteDangerous.SpanshImports.Infrastructure;

namespace Tools.Api.Modules.EliteDangerous;

public static class EliteDangerousModule
{
    public static IHostApplicationBuilder AddEliteDangerousModule(this IHostApplicationBuilder builder)
    {
        builder.Services.AddSingleton<IRouteImporter, SpanshJsonRouteImporter>();

        builder.Services.AddScoped<IItineraryRepository, PostgresItineraryRepository>();

        builder.Services.AddScoped<ListItinerariesUseCase>();
        builder.Services.AddScoped<GetItineraryUseCase>();
        builder.Services.AddScoped<ImportItineraryUseCase>();
        builder.Services.AddScoped<UpdateProgressUseCase>();
        builder.Services.AddScoped<RenameItineraryUseCase>();
        builder.Services.AddScoped<ExportItineraryUseCase>();
        builder.Services.AddScoped<DeleteItineraryUseCase>();

        builder.Services.AddScoped<IExobioHistoryRepository, PostgresExobioHistoryRepository>();

        builder.Services.AddScoped<RecordSamplesUseCase>();
        builder.Services.AddScoped<RecordSalesUseCase>();
        builder.Services.AddScoped<RecordDeathsUseCase>();
        builder.Services.AddScoped<GetExobioHistoryUseCase>();

        builder.Services.AddMemoryCache();
        builder.Services.Configure<GalaxyOptions>(builder.Configuration.GetSection(GalaxyOptions.SectionName));
        AddGalaxyClient<SpanshKnownBodiesSource>(builder, SpanshKnownBodiesSource.BaseUrl);
        AddGalaxyClient<EdsmKnownBodiesSource>(builder, EdsmKnownBodiesSource.BaseUrl);
        AddGalaxyClient<EdGalaxyDataFootfallSource>(builder, EdGalaxyDataFootfallSource.BaseUrl);
        // Ordre d'essai des bases de la galaxie : Spansh, puis EDSM en secours.
        builder.Services.AddTransient<IKnownBodiesSource>(services => services.GetRequiredService<SpanshKnownBodiesSource>());
        builder.Services.AddTransient<IKnownBodiesSource>(services => services.GetRequiredService<EdsmKnownBodiesSource>());
        builder.Services.AddTransient<IFootfallSource>(services => services.GetRequiredService<EdGalaxyDataFootfallSource>());

        builder.Services.AddScoped<GetKnownBodiesUseCase>();
        builder.Services.AddScoped<GetBodiesFootfallUseCase>();
        AddGalaxyClient<SpanshInhabitedSystemSource>(builder, SpanshKnownBodiesSource.BaseUrl);
        builder.Services.AddTransient<IInhabitedSystemSource>(services => services.GetRequiredService<SpanshInhabitedSystemSource>());
        builder.Services.AddScoped<GetNearestInhabitedSystemUseCase>();

        builder.Services.AddSingleton<ICarrierRouteReader, SpanshCarrierRouteReader>();
        AddGalaxyClient<SpanshSystemPositionSource>(builder, SpanshKnownBodiesSource.BaseUrl);
        builder.Services.AddTransient<ISystemPositionSource>(services => services.GetRequiredService<SpanshSystemPositionSource>());
        builder.Services.AddScoped<IFleetCarrierRepository, PostgresFleetCarrierRepository>();
        builder.Services.AddScoped<FleetCarrierSettingsReader>();
        AddGalaxyClient<SpanshCarrierRoutePlanner>(builder, SpanshKnownBodiesSource.BaseUrl);
        builder.Services.AddTransient<ICarrierRoutePlanner>(services => services.GetRequiredService<SpanshCarrierRoutePlanner>());
        builder.Services.AddScoped<CarrierRouteFollower>();

        builder.Services.AddScoped<ListFleetCarriersUseCase>();
        builder.Services.AddScoped<RecordFleetCarrierUseCase>();
        builder.Services.AddScoped<ImportCarrierRouteUseCase>();
        builder.Services.AddScoped<PlanCarrierRouteUseCase>();
        builder.Services.AddScoped<FollowPlannedCarrierRouteUseCase>();
        builder.Services.AddScoped<AbandonCarrierRouteUseCase>();

        // Alerte hebdomadaire de solde bas.
        builder.Services.AddScoped<CarrierBalanceNotifier>();
        builder.Services.AddHostedService<CarrierBalanceSchedulerService>();

        // État du commandant lu dans le journal : stocks, ingénieurs, équipement des vaisseaux.
        builder.Services.AddScoped<ICommanderStateRepository, PostgresCommanderStateRepository>();
        builder.Services.AddScoped<ListCommanderStatesUseCase>();
        builder.Services.AddScoped<RecordCommanderStateUseCase>();

        // Ingénierie : plans, wishlist, liste de courses, ingénieurs, courtiers.
        builder.Services.AddScoped<IEngineeringCatalogue, PostgresEngineeringCatalogue>();
        builder.Services.AddScoped<IEngineeringWishlistRepository, PostgresEngineeringWishlistRepository>();
        builder.Services.AddScoped<ListEngineeringFleetUseCase>();
        builder.Services.AddScoped<ListShipBlueprintsUseCase>();
        builder.Services.AddScoped<WishlistRollsReader>();
        builder.Services.AddScoped<ListWishlistUseCase>();
        builder.Services.AddScoped<PreviewAutomaticRollsUseCase>();
        builder.Services.AddScoped<AddWishlistLineUseCase>();
        builder.Services.AddScoped<UpdateWishlistLineUseCase>();
        builder.Services.AddScoped<RemoveWishlistLineUseCase>();
        builder.Services.AddSingleton<ITradePlanner, OrToolsTradePlanner>();
        builder.Services.AddSingleton<ITradeMemory, InMemoryTradeMemory>();
        builder.Services.AddScoped<ShoppingListReader>();
        builder.Services.AddScoped<ListShoppingListsUseCase>();
        builder.Services.AddScoped<ICraftWishRepository, PostgresCraftWishRepository>();
        builder.Services.AddScoped<ListCraftRecipesUseCase>();
        builder.Services.AddScoped<ListStoredItemsUseCase>();
        builder.Services.AddScoped<ListCraftWishesUseCase>();
        builder.Services.AddScoped<SaveCraftWishUseCase>();
        builder.Services.AddScoped<ListEngineerPlansUseCase>();
        AddGalaxyClient<SpanshMaterialTraderSource>(builder, SpanshKnownBodiesSource.BaseUrl);
        builder.Services.AddTransient<IMaterialTraderSource>(services => services.GetRequiredService<SpanshMaterialTraderSource>());
        builder.Services.AddScoped<NearestTraderFinder>();
        builder.Services.AddScoped<ListNearestTradersUseCase>();

        // Équipement : vaisseaux du jeu, modules, fiche chiffrée, projets du commandant.
        builder.Services.AddScoped<IOutfittingCatalogue, PostgresOutfittingCatalogue>();
        builder.Services.AddScoped<IShipBuildRepository, PostgresShipBuildRepository>();
        builder.Services.AddScoped<ListShipOffersUseCase>();
        builder.Services.AddScoped<GetStockShipUseCase>();
        builder.Services.AddScoped<FleetShipReader>();
        builder.Services.AddScoped<GetFleetShipUseCase>();
        builder.Services.AddScoped<ListSlotModulesUseCase>();
        builder.Services.AddScoped<EvaluateBuildUseCase>();
        builder.Services.AddScoped<ListShipBuildsUseCase>();
        builder.Services.AddScoped<AddShipBuildUseCase>();
        builder.Services.AddScoped<UpdateShipBuildUseCase>();
        builder.Services.AddScoped<DeleteShipBuildUseCase>();
        builder.Services.AddScoped<BuildWishlist>();
        AddGalaxyClient<SpanshModuleSellerSource>(builder, SpanshKnownBodiesSource.BaseUrl);
        builder.Services.AddTransient<IModuleSellerSource>(services => services.GetRequiredService<SpanshModuleSellerSource>());
        builder.Services.AddTransient<ISellerSearchPage>(services => services.GetRequiredService<SpanshModuleSellerSource>());
        builder.Services.AddScoped<ModuleSellerFinder>();
        builder.Services.AddScoped<SoughtItemReader>();
        builder.Services.AddScoped<ListModuleSellersUseCase>();
        builder.Services.AddScoped<CreateSellerSearchPageUseCase>();

        // Recherche dans la galaxie : corps célestes, systèmes, itinéraire à partir des résultats, recherches enregistrées.
        AddGalaxyClient<SpanshBodySearchSource>(builder, SpanshKnownBodiesSource.BaseUrl);
        AddGalaxyClient<SpanshSystemSearchSource>(builder, SpanshKnownBodiesSource.BaseUrl);
        AddGalaxyClient<SpanshBodyRoutePlanner>(builder, SpanshKnownBodiesSource.BaseUrl);
        AddGalaxyClient<SpanshSystemNameSource>(builder, SpanshKnownBodiesSource.BaseUrl);
        builder.Services.AddTransient<IBodySearchSource>(services => services.GetRequiredService<SpanshBodySearchSource>());
        builder.Services.AddTransient<ISystemSearchSource>(services => services.GetRequiredService<SpanshSystemSearchSource>());
        builder.Services.AddTransient<IBodyRoutePlanner>(services => services.GetRequiredService<SpanshBodyRoutePlanner>());
        builder.Services.AddTransient<ISystemNameSource>(services => services.GetRequiredService<SpanshSystemNameSource>());
        builder.Services.AddScoped<ISavedSearchRepository, PostgresSavedSearchRepository>();
        builder.Services.AddScoped<ListSearchesUseCase>();
        builder.Services.AddScoped<SaveSearchUseCase>();
        builder.Services.AddScoped<UpdateSearchUseCase>();
        builder.Services.AddScoped<DeleteSearchUseCase>();
        builder.Services.AddScoped<SaveSystemSearchUseCase>();
        builder.Services.AddScoped<UpdateSystemSearchUseCase>();
        builder.Services.AddScoped<DeleteSystemSearchUseCase>();
        builder.Services.AddScoped<SearchBodiesUseCase>();
        builder.Services.AddScoped<SearchSystemsUseCase>();
        builder.Services.AddScoped<CreateBodyItineraryUseCase>();
        builder.Services.AddScoped<SuggestSystemNamesUseCase>();
        AddGalaxyClient<SpanshTravelRoutePlanner>(builder, SpanshKnownBodiesSource.BaseUrl);
        builder.Services.AddTransient<ITravelRoutePlanner>(services => services.GetRequiredService<SpanshTravelRoutePlanner>());
        builder.Services.AddScoped<StartTravelPlanUseCase>();
        builder.Services.AddScoped<GetTravelPlanUseCase>();
        builder.Services.AddScoped<CreateTravelItineraryUseCase>();

        // Textes du jeu par langue, appris du journal.
        builder.Services.AddScoped<IGameTextRepository, PostgresGameTextRepository>();
        builder.Services.AddScoped<ListGameTextsUseCase>();
        builder.Services.AddScoped<LearnGameTextsUseCase>();

        // Extracteur des données de référence. Sources par ordre de priorité : les données fixes d'abord (elles
        // ne contiennent que ce qui manque ailleurs ou doit l'emporter), puis FDevIDs, puis EDEngineer ;
        // Coriolis est seul à donner les caractéristiques d'équipement.
        builder.Services.AddTransient<IEliteDataSource, EddiscoveryFixedSource>();
        AddExtractionSource<FdevIdsSource>(builder, FdevIdsSource.BaseUrl);
        AddExtractionSource<EdEngineerSource>(builder, EdEngineerSource.BaseUrl);
        AddExtractionSource<CoriolisSource>(builder, CoriolisSource.BaseUrl);
        builder.Services.AddTransient<IGameExtractor, EliteDangerousExtractor>();

        // Synchro en base des fichiers de l'extracteur, lus sur le CDN des assets ; lancée après chaque mise à jour.
        builder.Services.AddHttpClient<IEliteReferenceSource, EliteAssetsReferenceSource>((services, client) =>
        {
            var appOptions = services.GetRequiredService<IOptions<AppOptions>>().Value;
            client.BaseAddress = new Uri($"{appOptions.AssetsBaseUrl.TrimEnd('/')}/tools_elite_dangerous/");
            client.Timeout = TimeSpan.FromSeconds(30);
        });
        builder.Services.AddScoped<IEliteReferenceRepository, PostgresEliteReferenceRepository>();
        builder.Services.AddScoped<EliteReferenceSynchronizer>();
        builder.Services.AddScoped<SyncEliteReferenceDataUseCase>();
        builder.Services.AddScoped<IExtractorSync, EliteExtractorSync>();

        // Écoute d'EDDN, le flux des données partagées en direct par les joueurs.
        builder.Services.Configure<EddnOptions>(builder.Configuration.GetSection(EddnOptions.SectionName));
        builder.Services.AddSingleton<EddnActivity>();
        builder.Services.AddSingleton<EddnMessageDispatcher>();
        builder.Services.AddScoped<GetEddnStatusUseCase>();
        builder.Services.AddHostedService<EddnListenerService>();
        builder.Services.AddSingleton(EddnTopic.Topic);
        builder.Services.AddScoped<GetEddnActivityUseCase>();
        builder.Services.AddHostedService<EddnActivityBroadcastService>();

        // Stations et marchés, relevés dans EDDN.
        builder.Services.AddScoped<IStationMarketRepository, PostgresStationMarketRepository>();
        builder.Services.AddScoped<MarketRecorder>();
        builder.Services.AddScoped<IStationOfferRepository, PostgresStationOfferRepository>();
        builder.Services.AddScoped<ListRareGoodsUseCase>();
        builder.Services.AddScoped<ListCheapGoodsBuyersUseCase>();
        builder.Services.AddScoped<ListServiceStationsUseCase>();
        builder.Services.AddScoped<IEddnMessageHandler, EddnMarketHandler>();

        // Conflits entre factions, relevés dans EDDN.
        builder.Services.AddScoped<ISystemConflictRepository, PostgresSystemConflictRepository>();
        builder.Services.AddScoped<ConflictRecorder>();
        builder.Services.AddScoped<IEddnMessageHandler, EddnConflictHandler>();

        // Powerplay des systèmes, relevé dans EDDN.
        builder.Services.AddScoped<ISystemPowerplayRepository, PostgresSystemPowerplayRepository>();
        builder.Services.AddScoped<PowerplayRecorder>();
        builder.Services.AddScoped<IEddnMessageHandler, EddnPowerplayHandler>();
        builder.Services.AddScoped<PowerplayCleaner>();
        builder.Services.AddSingleton<PowerplayChanges>();
        builder.Services.AddSingleton(PowerplayTopic.Topic);
        builder.Services.AddScoped<IPowerplaySearchRepository, PostgresPowerplaySearchRepository>();
        builder.Services.AddScoped<SearchPowerplaySystemsUseCase>();
        // Import à la demande du Powerplay et des marchés de toute la galaxie habitée. Le délai ne vaut que pour la réponse de
        // Spansh : le fichier, lu ensuite au fil de l'eau, n'est pas limité dans le temps.
        builder.Services.AddHttpClient<IPopulatedGalaxySource, SpanshPopulatedGalaxySource>(client =>
        {
            client.BaseAddress = new Uri(SpanshPopulatedGalaxySource.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(30);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Tools");
        });
        builder.Services.AddScoped<ISpanshImportRepository, PostgresSpanshImportRepository>();
        builder.Services.AddScoped<SystemImporter>();
        builder.Services.AddSingleton<SpanshImportRunner>();
        builder.Services.AddSingleton(SpanshImportTopic.Topic);
        builder.Services.AddScoped<GetLatestSpanshImportUseCase>();
        builder.Services.AddScoped<StartSpanshImportUseCase>();
        builder.Services.AddScoped<CancelSpanshImportUseCase>();

        // Pas de nettoyage dans les tests d'intégration : ils n'ont pas de base.
        if (!builder.Environment.IsEnvironment("Testing"))
        {
            builder.Services.AddHostedService<PowerplayCleanupService>();
            builder.Services.AddHostedService<PowerplayBroadcastService>();
        }

        return builder;
    }

    // Fichiers de référence téléchargés en entier : plus de temps que pour la galaxie.
    private static void AddExtractionSource<TSource>(IHostApplicationBuilder builder, string baseUrl)
        where TSource : class, IEliteDataSource
    {
        builder.Services.AddHttpClient<TSource>(client =>
        {
            client.BaseAddress = new Uri(baseUrl);
            client.Timeout = TimeSpan.FromSeconds(30);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Tools");
        });
        builder.Services.AddTransient<IEliteDataSource>(services => services.GetRequiredService<TSource>());
    }

    // Services publics : 10 s au plus, client identifié sans rien de personnel (EDSM refuse les appels anonymes).
    private static void AddGalaxyClient<TClient>(IHostApplicationBuilder builder, string baseUrl) where TClient : class
    {
        builder.Services.AddHttpClient<TClient>(client =>
        {
            client.BaseAddress = new Uri(baseUrl);
            client.Timeout = TimeSpan.FromSeconds(10);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Tools");
        });
    }
}

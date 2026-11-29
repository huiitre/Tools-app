using Microsoft.Extensions.Options;
using Tools.Api.Modules.Core.Common.Infrastructure;
using Tools.Api.Modules.Palworld.Breeding.Application.Ports;
using Tools.Api.Modules.Palworld.Breeding.Application.Usecases;
using Tools.Api.Modules.Palworld.Breeding.Infrastructure;
using Tools.Api.Modules.Palworld.Catalog.Application.Ports;
using Tools.Api.Modules.Palworld.Catalog.Application.Usecases;
using Tools.Api.Modules.Palworld.Catalog.Infrastructure;
using Tools.Api.Modules.Palworld.Common.Application.Ports;
using Tools.Api.Modules.Palworld.Common.Infrastructure;
using Tools.Api.Modules.Palworld.ServerData.Application.Ports;
using Tools.Api.Modules.Palworld.ServerData.Application.Services;
using Tools.Api.Modules.Palworld.ServerData.Application.Usecases;
using Tools.Api.Modules.Palworld.ServerData.Infrastructure;
using Tools.Api.Modules.Palworld.Sync.Application.Ports;
using Tools.Api.Modules.Palworld.Sync.Application.Usecases;
using Tools.Api.Modules.Palworld.Sync.Infrastructure;
using Tools.Api.Modules.Palworld.TierList.Application.Ports;
using Tools.Api.Modules.Palworld.TierList.Application.Usecases;
using Tools.Api.Modules.Palworld.TierList.Infrastructure;

namespace Tools.Api.Modules.Palworld;

public static class PalworldModule
{
    public static IHostApplicationBuilder AddPalworldModule(this IHostApplicationBuilder builder)
    {
        builder.Services.Configure<PalworldOptions>(builder.Configuration.GetSection(PalworldOptions.SectionName));

        // Données de l'extracteur lues en HTTP sur le CDN des assets, comme pour Temtem et Riot.
        builder.Services.AddHttpClient<PalworldAssetsReader>((services, client) =>
        {
            var appOptions = services.GetRequiredService<IOptions<AppOptions>>().Value;
            client.BaseAddress = new Uri($"{appOptions.AssetsBaseUrl.TrimEnd('/')}/tools_palworld/palworld/");
            client.Timeout = TimeSpan.FromSeconds(60);
        });
        builder.Services.AddSingleton<PalworldAssetUrlBuilder>();
        builder.Services.AddScoped<IPalLookupRepository, PostgresPalLookupRepository>();

        // Catalogue en lecture.
        builder.Services.AddScoped<IPalCatalogRepository, PostgresPalCatalogRepository>();
        builder.Services.AddScoped<IItemCatalogRepository, PostgresItemCatalogRepository>();
        builder.Services.AddScoped<IPassiveSkillCatalogRepository, PostgresPassiveSkillCatalogRepository>();
        builder.Services.AddScoped<IMerchantCatalogRepository, PostgresMerchantCatalogRepository>();
        builder.Services.AddScoped<ListPalsUseCase>();
        builder.Services.AddScoped<ListItemsUseCase>();
        builder.Services.AddScoped<ListPassiveSkillsUseCase>();
        builder.Services.AddScoped<ListMerchantsUseCase>();

        // Reproduction : calculée à chaque appel, rien n'est précalculé.
        builder.Services.AddScoped<IBreedingCatalogRepository, PostgresBreedingCatalogRepository>();
        builder.Services.AddScoped<GetBreedingResultUseCase>();
        builder.Services.AddScoped<ListBreedingParentsUseCase>();
        builder.Services.AddScoped<ListBreedingAsParentUseCase>();
        builder.Services.AddScoped<ListBreedingRulesUseCase>();

        // Tierlist.
        builder.Services.AddScoped<ITierListDataProvider, TierListAssetsDataProvider>();
        builder.Services.AddScoped<IPalTierRankingRepository, PostgresPalTierRankingRepository>();
        builder.Services.AddScoped<GetTierListUseCase>();
        builder.Services.AddScoped<SyncTierListUseCase>();

        // Synchronisation du catalogue depuis l'extracteur.
        builder.Services.AddScoped<IPalworldSyncDataProvider, PalworldAssetsSyncDataProvider>();
        builder.Services.AddScoped<IPalworldCatalogueSyncRepository, PostgresPalworldCatalogueSyncRepository>();
        builder.Services.AddScoped<SyncPalworldUseCase>();

        // Données du serveur : lectures, et import des snapshots déposés sur le disque du NAS.
        builder.Services.AddScoped<PostgresServerDataQueryRepository>();
        builder.Services.AddScoped<IGuildQueryRepository>(services => services.GetRequiredService<PostgresServerDataQueryRepository>());
        builder.Services.AddScoped<IPalInstanceQueryRepository>(services => services.GetRequiredService<PostgresServerDataQueryRepository>());
        builder.Services.AddScoped<IServerInventoryQueryRepository>(services => services.GetRequiredService<PostgresServerDataQueryRepository>());
        builder.Services.AddScoped<IServerDataRepository, PostgresServerDataRepository>();
        builder.Services.AddSingleton<IServerSnapshotSource, ServerSnapshotFileSource>();
        builder.Services.AddScoped<ServerSnapshotImporter>();
        builder.Services.AddScoped<ImportServerSnapshotsUseCase>();
        builder.Services.AddScoped<ListGuildsUseCase>();
        builder.Services.AddScoped<GetServerInventoryUseCase>();
        builder.Services.AddScoped<ListBasePalsUseCase>();
        builder.Services.AddScoped<ListPalInstanceHistoryUseCase>();
        builder.Services.AddHostedService<PalworldServerDataSchedulerService>();

        return builder;
    }
}

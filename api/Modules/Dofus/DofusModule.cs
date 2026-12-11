using Microsoft.Extensions.Options;
using Tools.Api.Modules.Core.Common.Infrastructure;
using Tools.Api.Modules.Dofus.Almanax.Application.Ports;
using Tools.Api.Modules.Dofus.Almanax.Application.Services;
using Tools.Api.Modules.Dofus.Almanax.Application.Usecases;
using Tools.Api.Modules.Dofus.Almanax.Infrastructure;
using Tools.Api.Modules.Dofus.Almanax.Infrastructure.Scheduling;
using Tools.Api.Modules.Dofus.Sync.Application.Ports;
using Tools.Api.Modules.Dofus.Sync.Application.Services;
using Tools.Api.Modules.Dofus.Sync.Application.Usecases;
using Tools.Api.Modules.Dofus.Sync.Infrastructure;
using Tools.Api.Modules.Dofus.Breeds.Application.Ports;
using Tools.Api.Modules.Dofus.Breeds.Application.Usecases;
using Tools.Api.Modules.Dofus.Breeds.Infrastructure;
using Tools.Api.Modules.Dofus.Catalogue.Application.Ports;
using Tools.Api.Modules.Dofus.Catalogue.Application.Usecases;
using Tools.Api.Modules.Dofus.Catalogue.Infrastructure;
using Tools.Api.Modules.Dofus.Common.Infrastructure;
using Tools.Api.Modules.Dofus.Game.Application.Ports;
using Tools.Api.Modules.Dofus.Game.Application.Usecases;
using Tools.Api.Modules.Dofus.Game.Infrastructure;
using Tools.Api.Modules.Dofus.Items.Application.Ports;
using Tools.Api.Modules.Dofus.Items.Application.Usecases;
using Tools.Api.Modules.Dofus.Items.Infrastructure;
using Tools.Api.Modules.Dofus.ItemTypes.Application.Ports;
using Tools.Api.Modules.Dofus.ItemTypes.Application.Usecases;
using Tools.Api.Modules.Dofus.ItemTypes.Infrastructure;
using Tools.Api.Modules.Dofus.Jobs.Application.Ports;
using Tools.Api.Modules.Dofus.Jobs.Application.Usecases;
using Tools.Api.Modules.Dofus.Jobs.Infrastructure;
using Tools.Api.Modules.Dofus.Workshops.Application.Ports;
using Tools.Api.Modules.Dofus.Workshops.Application.Usecases;
using Tools.Api.Modules.Dofus.Workshops.Infrastructure;

namespace Tools.Api.Modules.Dofus;

public static class DofusModule
{
    public static IHostApplicationBuilder AddDofusModule(this IHostApplicationBuilder builder)
    {
        builder.Services.AddSingleton<DofusAssetUrlBuilder>();
        builder.Services.AddSingleton<ItemDetailsLoader>();

        // Versions et serveurs de jeu.
        builder.Services.AddScoped<IGameRepository, PostgresGameRepository>();
        builder.Services.AddScoped<ListGameVersionsUseCase>();
        builder.Services.AddScoped<ListGameServersUseCase>();

        // Référentiels en lecture, alimentés par la synchronisation.
        builder.Services.AddScoped<IItemTypeRepository, PostgresItemTypeRepository>();
        builder.Services.AddScoped<ListItemTypesUseCase>();
        builder.Services.AddScoped<IItemRepository, PostgresItemRepository>();
        builder.Services.AddScoped<GetItemsMetadataUseCase>();
        builder.Services.AddScoped<IItemPriceRepository, PostgresItemPriceRepository>();
        builder.Services.AddScoped<GetItemPricesUseCase>();
        builder.Services.AddScoped<UpdateItemPricesUseCase>();
        builder.Services.AddScoped<IBreedRepository, PostgresBreedRepository>();
        builder.Services.AddScoped<ListBreedsUseCase>();
        builder.Services.AddScoped<IJobRepository, PostgresJobRepository>();
        builder.Services.AddScoped<ListJobsUseCase>();

        // Catalogue des objets.
        builder.Services.AddScoped<ICatalogueRepository, PostgresCatalogueRepository>();
        builder.Services.AddScoped<SearchCatalogueUseCase>();
        builder.Services.AddScoped<GetCatalogueColumnsUseCase>();
        builder.Services.AddScoped<GetCatalogueRecipeUseCase>();

        // Synchronisation depuis les fichiers de l'extracteur publiés sur le CDN (gros fichiers : 120 s).
        builder.Services.AddHttpClient<DofusAssetsReader>((services, client) =>
        {
            var appOptions = services.GetRequiredService<IOptions<AppOptions>>().Value;
            client.BaseAddress = new Uri($"{appOptions.AssetsBaseUrl.TrimEnd('/')}/tools_dofus/");
            client.Timeout = TimeSpan.FromSeconds(120);
        }).RemoveAllLoggers(); // ~10 000 vérifications d'images par synchro : pas une ligne de log par requête
        builder.Services.AddScoped<IDofus3SyncDataProvider, Dofus3AssetsSyncDataProvider>();
        builder.Services.AddScoped<IRetroSyncDataProvider, RetroAssetsSyncDataProvider>();
        builder.Services.AddScoped<IDofusImageChecker, CdnDofusImageChecker>();
        builder.Services.AddScoped<IDofusSyncRepository, PostgresDofusSyncRepository>();
        builder.Services.AddScoped<DofusCatalogueSync>();
        builder.Services.AddScoped<WorkshopRecipeAligner>();
        builder.Services.AddScoped<SyncDofusDataUseCase>();

        // Almanax : calendrier, abonnements et notification quotidienne des abonnés.
        builder.Services.AddScoped<IAlmanaxReader, PostgresAlmanaxReader>();
        builder.Services.AddScoped<IAlmanaxSubscriptionRepository, PostgresAlmanaxSubscriptionRepository>();
        builder.Services.AddScoped<AlmanaxSubscriptionNotifier>();
        builder.Services.AddScoped<GetAlmanaxCalendarUseCase>();
        builder.Services.AddScoped<GetMyAlmanaxSubscriptionsUseCase>();
        builder.Services.AddScoped<AddAlmanaxSubscriptionUseCase>();
        builder.Services.AddScoped<RemoveAlmanaxSubscriptionUseCase>();
        builder.Services.AddScoped<TriggerAlmanaxNotificationsUseCase>();
        builder.Services.AddHostedService<AlmanaxNotificationSchedulerService>();

        // Ateliers et leurs tags.
        builder.Services.AddScoped<IWorkshopRepository, PostgresWorkshopRepository>();
        builder.Services.AddScoped<IWorkshopTagRepository, PostgresWorkshopTagRepository>();
        builder.Services.AddScoped<IWorkshopReader, PostgresWorkshopReader>();
        builder.Services.AddScoped<ListWorkshopsUseCase>();
        builder.Services.AddScoped<GetWorkshopDetailUseCase>();
        builder.Services.AddScoped<CreateWorkshopUseCase>();
        builder.Services.AddScoped<UpdateWorkshopUseCase>();
        builder.Services.AddScoped<DeleteWorkshopUseCase>();
        builder.Services.AddScoped<AddTagsToWorkshopUseCase>();
        builder.Services.AddScoped<RemoveTagFromWorkshopUseCase>();
        builder.Services.AddScoped<ListWorkshopTagsUseCase>();
        builder.Services.AddScoped<CreateWorkshopTagUseCase>();
        builder.Services.AddScoped<UpdateWorkshopTagUseCase>();
        builder.Services.AddScoped<DeleteWorkshopTagUseCase>();

        // Objets et ingrédients d'atelier.
        builder.Services.AddScoped<IWorkshopItemRepository, PostgresWorkshopItemRepository>();
        builder.Services.AddScoped<SearchCraftableItemsUseCase>();
        builder.Services.AddScoped<AddItemsToWorkshopUseCase>();
        builder.Services.AddScoped<AddWorkshopLinkUseCase>();
        builder.Services.AddScoped<UpdateWorkshopLinkUseCase>();
        builder.Services.AddScoped<DeleteWorkshopLinkUseCase>();
        builder.Services.AddScoped<AddBreedsToWorkshopUseCase>();
        builder.Services.AddScoped<RemoveBreedFromWorkshopUseCase>();
        builder.Services.AddScoped<AddJobsToWorkshopUseCase>();
        builder.Services.AddScoped<RemoveJobFromWorkshopUseCase>();
        builder.Services.AddScoped<ImportWorkshopUseCase>();
        builder.Services.AddScoped<DeleteWorkshopItemUseCase>();
        builder.Services.AddScoped<UpdateWorkshopItemQuantityUseCase>();
        builder.Services.AddScoped<CraftIngredientUseCase>();
        builder.Services.AddScoped<UncraftIngredientUseCase>();
        builder.Services.AddScoped<UpdateIngredientQuantityObtainedUseCase>();

        return builder;
    }
}

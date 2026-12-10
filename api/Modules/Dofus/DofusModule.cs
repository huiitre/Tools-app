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
        builder.Services.AddScoped<IBreedRepository, PostgresBreedRepository>();
        builder.Services.AddScoped<ListBreedsUseCase>();
        builder.Services.AddScoped<IJobRepository, PostgresJobRepository>();
        builder.Services.AddScoped<ListJobsUseCase>();

        // Catalogue des objets.
        builder.Services.AddScoped<ICatalogueRepository, PostgresCatalogueRepository>();
        builder.Services.AddScoped<SearchCatalogueUseCase>();
        builder.Services.AddScoped<GetCatalogueColumnsUseCase>();
        builder.Services.AddScoped<GetCatalogueRecipeUseCase>();

        return builder;
    }
}

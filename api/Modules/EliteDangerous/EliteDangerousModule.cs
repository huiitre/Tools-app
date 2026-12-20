using Tools.Api.Modules.EliteDangerous.Itineraries.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Itineraries.Application.Usecases;
using Tools.Api.Modules.EliteDangerous.Itineraries.Infrastructure;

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

        return builder;
    }
}

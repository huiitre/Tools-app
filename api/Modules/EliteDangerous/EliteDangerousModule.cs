using Tools.Api.Modules.EliteDangerous.Exobiology.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Exobiology.Application.Usecases;
using Tools.Api.Modules.EliteDangerous.Exobiology.Infrastructure;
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

        builder.Services.AddScoped<IExobioHistoryRepository, PostgresExobioHistoryRepository>();

        builder.Services.AddScoped<RecordSamplesUseCase>();
        builder.Services.AddScoped<RecordSalesUseCase>();
        builder.Services.AddScoped<RecordDeathsUseCase>();
        builder.Services.AddScoped<GetExobioHistoryUseCase>();

        return builder;
    }
}

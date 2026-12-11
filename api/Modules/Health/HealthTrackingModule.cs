using Tools.Api.Modules.Health.WeightLogs.Application.Ports;
using Tools.Api.Modules.Health.WeightLogs.Application.Usecases;
using Tools.Api.Modules.Health.WeightLogs.Infrastructure;

namespace Tools.Api.Modules.Health;

// Module métier Health. Distinct de Core/Health/HealthModule, qui sert les sondes /health.
public static class HealthTrackingModule
{
    public static IHostApplicationBuilder AddHealthTrackingModule(this IHostApplicationBuilder builder)
    {
        builder.Services.AddScoped<IWeightLogRepository, PostgresWeightLogRepository>();

        builder.Services.AddScoped<ListMyWeightLogsUseCase>();
        builder.Services.AddScoped<CreateWeightLogUseCase>();
        builder.Services.AddScoped<UpdateWeightLogUseCase>();
        builder.Services.AddScoped<DeleteWeightLogUseCase>();

        return builder;
    }
}

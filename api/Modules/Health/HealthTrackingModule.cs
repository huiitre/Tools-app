using Tools.Api.Modules.Health.Meals.Application.Ports;
using Tools.Api.Modules.Health.Meals.Application.Usecases;
using Tools.Api.Modules.Health.Meals.Infrastructure;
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

        builder.Services.AddScoped<IMealRepository, PostgresMealRepository>();

        builder.Services.AddScoped<ListMyMealsUseCase>();
        builder.Services.AddScoped<CreateMealUseCase>();
        builder.Services.AddScoped<UpdateMealUseCase>();
        builder.Services.AddScoped<DeleteMealUseCase>();

        return builder;
    }
}

using Tools.Api.Modules.Dofus.Game.Application.Ports;
using Tools.Api.Modules.Dofus.Game.Application.Usecases;
using Tools.Api.Modules.Dofus.Game.Infrastructure;

namespace Tools.Api.Modules.Dofus;

public static class DofusModule
{
    public static IHostApplicationBuilder AddDofusModule(this IHostApplicationBuilder builder)
    {
        builder.Services.AddScoped<IGameRepository, PostgresGameRepository>();
        builder.Services.AddScoped<ListGameVersionsUseCase>();
        builder.Services.AddScoped<ListGameServersUseCase>();

        return builder;
    }
}

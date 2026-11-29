using Tools.Api.Modules.Todolists.Application.Ports;
using Tools.Api.Modules.Todolists.Application.Usecases;
using Tools.Api.Modules.Todolists.Infrastructure;

namespace Tools.Api.Modules.Todolists;

public static class TodolistsModule
{
    public static IHostApplicationBuilder AddTodolistsModule(this IHostApplicationBuilder builder)
    {
        builder.Services.AddScoped<ITodolistRepository, PostgresTodolistRepository>();
        builder.Services.AddScoped<ITodoRepository, PostgresTodoRepository>();

        builder.Services.AddScoped<ListMyTodolistsUseCase>();
        builder.Services.AddScoped<CreateTodolistUseCase>();
        builder.Services.AddScoped<UpdateTodolistUseCase>();
        builder.Services.AddScoped<DeleteTodolistUseCase>();

        builder.Services.AddScoped<ListTodosUseCase>();
        builder.Services.AddScoped<CreateTodoUseCase>();
        builder.Services.AddScoped<UpdateTodoUseCase>();
        builder.Services.AddScoped<DeleteTodoUseCase>();

        return builder;
    }
}

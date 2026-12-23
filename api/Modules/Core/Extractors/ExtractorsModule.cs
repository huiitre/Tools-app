using Tools.Api.Modules.Core.Extractors.Application;
using Tools.Api.Modules.Core.Extractors.Application.Ports;
using Tools.Api.Modules.Core.Extractors.Application.Services;
using Tools.Api.Modules.Core.Extractors.Application.Usecases;
using Tools.Api.Modules.Core.Extractors.Infrastructure;

namespace Tools.Api.Modules.Core.Extractors;

// Socle commun des extracteurs ; chaque jeu enregistre son IGameExtractor dans son propre module.
public static class ExtractorsModule
{
    public static IHostApplicationBuilder AddExtractorsModule(this IHostApplicationBuilder builder)
    {
        builder.Services.Configure<ExtractorsOptions>(builder.Configuration.GetSection(ExtractorsOptions.SectionName));
        builder.Services.AddSingleton<IExtractorOutputStore, FileSystemExtractorOutputStore>();
        builder.Services.AddScoped<ExtractionRunner>();
        builder.Services.AddScoped<RunExtractorUseCase>();
        builder.Services.AddHostedService<ExtractorSchedulerService>();
        return builder;
    }
}

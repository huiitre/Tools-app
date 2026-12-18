using Microsoft.Extensions.Options;
using Tools.Api.Modules.Bourse.Accounts.Application.Ports;
using Tools.Api.Modules.Bourse.Accounts.Application.Services;
using Tools.Api.Modules.Bourse.Accounts.Application.Usecases;
using Tools.Api.Modules.Bourse.Accounts.Infrastructure;
using Tools.Api.Modules.Bourse.Analysis.Application.Usecases;
using Tools.Api.Modules.Bourse.Contributions.Application.Ports;
using Tools.Api.Modules.Bourse.Contributions.Application.Services;
using Tools.Api.Modules.Bourse.Contributions.Application.Usecases;
using Tools.Api.Modules.Bourse.Contributions.Infrastructure;
using Tools.Api.Modules.Bourse.Imports.Application.Ports;
using Tools.Api.Modules.Bourse.Imports.Application.Services;
using Tools.Api.Modules.Bourse.Imports.Application.Usecases;
using Tools.Api.Modules.Bourse.Imports.Infrastructure;
using Tools.Api.Modules.Bourse.Imports.Infrastructure.Fortuneo;
using Tools.Api.Modules.Bourse.Instruments.Application.Ports;
using Tools.Api.Modules.Bourse.Instruments.Application.Services;
using Tools.Api.Modules.Bourse.Instruments.Application.Usecases;
using Tools.Api.Modules.Bourse.Instruments.Infrastructure;
using Tools.Api.Modules.Bourse.Instruments.Infrastructure.Scheduling;
using Tools.Api.Modules.Bourse.Instruments.Infrastructure.Yahoo;
using Tools.Api.Modules.Bourse.Savings.Application.Ports;
using Tools.Api.Modules.Bourse.Savings.Application.Usecases;
using Tools.Api.Modules.Bourse.Savings.Infrastructure;

namespace Tools.Api.Modules.Bourse;

public static class BourseModule
{
    public static IHostApplicationBuilder AddBourseModule(this IHostApplicationBuilder builder)
    {
        AddInfrastructure(builder);
        AddServices(builder.Services);
        AddUseCases(builder.Services);

        builder.Services.AddHostedService<InstrumentPriceSchedulerService>();

        return builder;
    }

    private static void AddInfrastructure(IHostApplicationBuilder builder)
    {
        builder.Services.AddScoped<IInstrumentRepository, PostgresInstrumentRepository>();
        builder.Services.AddScoped<IInstrumentPriceRepository, PostgresInstrumentPriceRepository>();
        builder.Services.AddScoped<IAccountRepository, PostgresAccountRepository>();
        builder.Services.AddScoped<IOperationRepository, PostgresOperationRepository>();
        builder.Services.AddScoped<IImportRepository, PostgresImportRepository>();
        builder.Services.AddScoped<ILabelMappingRepository, PostgresLabelMappingRepository>();
        builder.Services.AddScoped<ISavingsRepository, PostgresSavingsRepository>();
        builder.Services.AddScoped<IMonthlyContributionRepository, PostgresMonthlyContributionRepository>();

        // Un lecteur par courtier : en ajouter un suffit à ouvrir le courtier à la création de compte.
        builder.Services.AddSingleton<IBrokerStatementReader, FortuneoStatementReader>();

        // La source des cours est choisie ici : en changer ne touche ni les services ni les use cases.
        builder.Services.Configure<YahooFinanceOptions>(builder.Configuration.GetSection(YahooFinanceOptions.SectionName));
        builder.Services.AddHttpClient<IMarketDataProvider, YahooFinanceProvider>((services, client) =>
        {
            var options = services.GetRequiredService<IOptions<YahooFinanceOptions>>().Value;
            client.BaseAddress = new Uri($"{options.BaseUrl.TrimEnd('/')}/");
            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
            client.DefaultRequestHeaders.UserAgent.ParseAdd(options.UserAgent);
        });
    }

    private static void AddServices(IServiceCollection services)
    {
        services.AddSingleton<BrokerStatementReaders>();
        services.AddScoped<InstrumentRegistry>();
        services.AddScoped<InstrumentPriceSynchronizer>();
        services.AddScoped<OperationAmountsCipher>();
        services.AddScoped<MonthlyContributionCipher>();
        services.AddScoped<StatementAnalyzer>();
    }

    private static void AddUseCases(IServiceCollection services)
    {
        services.AddScoped<ListMyInstrumentsUseCase>();
        services.AddScoped<FollowInstrumentUseCase>();
        services.AddScoped<UnfollowInstrumentUseCase>();

        services.AddScoped<ListMyAccountsUseCase>();
        services.AddScoped<CreateAccountUseCase>();
        services.AddScoped<DeleteAccountUseCase>();
        services.AddScoped<ListAccountOperationsUseCase>();

        services.AddScoped<ListBrokersUseCase>();
        services.AddScoped<PreviewImportUseCase>();
        services.AddScoped<ImportStatementUseCase>();
        services.AddScoped<ListAccountImportsUseCase>();
        services.AddScoped<MapStatementLabelUseCase>();

        services.AddScoped<ListSavingsProductsUseCase>();
        services.AddScoped<SetSavingsRateUseCase>();

        services.AddScoped<GetAccountSummaryUseCase>();
        services.AddScoped<ProjectInvestmentUseCase>();
        services.AddScoped<SimulatePlanUseCase>();

        services.AddScoped<ListMyMonthlyContributionsUseCase>();
        services.AddScoped<SaveMyMonthlyContributionsUseCase>();
    }
}

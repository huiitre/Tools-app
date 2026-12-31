using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Tools.Api.Modules.EliteDangerous.Eddn.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Eddn.Application.Services;
using Tools.Api.Modules.EliteDangerous.Eddn.Domain;
using Tools.Api.Modules.EliteDangerous.Powerplay.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Powerplay.Application.Services;
using Tools.Api.Modules.EliteDangerous.Powerplay.Domain;
using Tools.Api.Modules.EliteDangerous.Powerplay.Infrastructure;
using Xunit;

namespace Tools.Api.UnitTests.Modules.EliteDangerous;

// Messages réels, relevés sur EDDN le 30/12/2026.
public sealed class PowerplayTests
{
    private const string Controlled = """
        {"event":"FSDJump","StarSystem":"Lazdones","timestamp":"2026-12-30T21:44:29Z","SystemAddress":7266950522297,
         "StarPos":[-70.875,-2.46875,45.75],"ControllingPower":"Yuri Grom","Powers":["Li Yong-Rui","Pranav Antal","Yuri Grom"],
         "PowerplayState":"Fortified","PowerplayStateControlProgress":0.112783,"PowerplayStateReinforcement":9,
         "PowerplayStateUndermining":6500}
        """;

    private const string Contested = """
        {"event":"FSDJump","StarSystem":"Pegasi Sector OD-P a7-0","timestamp":"2026-12-30T21:44:33Z","SystemAddress":5355287235376,
         "StarPos":[-109.84375,-29.3125,-44.5625],"Powers":["Pranav Antal"],"PowerplayState":"Unoccupied",
         "PowerplayConflictProgress":[{"Power":"Pranav Antal","ConflictProgress":0.003}]}
        """;

    private const string Neutral = """
        {"event":"FSDJump","StarSystem":"Lazdones","timestamp":"2026-12-30T21:50:00Z","SystemAddress":7266950522297,
         "StarPos":[-70.875,-2.46875,45.75]}
        """;

    private static readonly DateTime Now = new(2026, 12, 30, 22, 0, 0, DateTimeKind.Utc);

    private static SystemPowerplay Read(string json) => EddnPowerplayHandler.Read(JsonDocument.Parse(json).RootElement)!;

    [Fact]
    public void Un_systeme_controle_est_lu_en_entier()
    {
        var powerplay = Read(Controlled);

        Assert.Equal((7266950522297, "Lazdones", -70.875, 45.75), (powerplay.SystemAddress, powerplay.Name, powerplay.X, powerplay.Z));
        Assert.Equal(("Fortified", "Yuri Grom"), (powerplay.State, powerplay.ControllingPower));
        Assert.Equal(["Li Yong-Rui", "Pranav Antal", "Yuri Grom"], powerplay.Powers);
        Assert.Equal((0.112783, 9, 6500), (powerplay.ControlProgress, powerplay.Reinforcement, powerplay.Undermining));
        Assert.Equal(new DateOnly(2026, 12, 30), powerplay.Day);
        Assert.Equal(DateTimeKind.Utc, powerplay.ObservedAt.Kind);
    }

    [Fact]
    public void Un_systeme_dispute_donne_la_progression_de_chaque_puissance()
    {
        var powerplay = Read(Contested);

        Assert.Null(powerplay.ControllingPower);
        Assert.Equal(0.003, powerplay.ConflictProgress["Pranav Antal"]);
    }

    [Fact]
    public void Un_message_sans_systeme_est_ignore() =>
        Assert.Null(EddnPowerplayHandler.Read(JsonDocument.Parse("""{"event":"FSDJump","PowerplayState":"Fortified"}""").RootElement));

    [Fact]
    public async Task Sans_powerplay_seul_un_systeme_connu_est_mis_a_jour_et_un_releve_du_futur_est_ecarte()
    {
        var repository = new RecordingRepository();
        var recorder = new PowerplayRecorder(repository);

        await recorder.Record(Read(Controlled), Now);
        await recorder.Record(Read(Neutral), Now);
        await recorder.Record(Read(Controlled) with { ObservedAt = Now.AddHours(1) }, Now);

        Assert.Equal(["Save Lazdones", "SaveIfKnown Lazdones"], repository.Calls);
    }

    [Fact]
    public async Task Une_panne_n_arrete_pas_l_ecoute_et_n_est_signalee_qu_au_debut_et_a_la_fin()
    {
        var repository = new RecordingRepository { Broken = true };
        var logger = new RecordingLogger();
        await using var services = new ServiceCollection()
            .AddSingleton<ISystemPowerplayRepository>(repository)
            .AddScoped<PowerplayRecorder>()
            .AddScoped<IEddnMessageHandler, EddnPowerplayHandler>()
            .BuildServiceProvider();
        var dispatcher = new EddnMessageDispatcher(new EddnActivity(), services.GetRequiredService<IServiceScopeFactory>(), logger);
        var message = new EddnMessage("journal", "FSDJump", "4.5.0.2", false, JsonDocument.Parse(Controlled).RootElement);

        await dispatcher.Dispatch(message);
        await dispatcher.Dispatch(message);
        repository.Broken = false;
        await dispatcher.Dispatch(message);
        await dispatcher.Dispatch(message with { Event = "Docked" });
        await dispatcher.Dispatch(message with { IsTest = true });
        await dispatcher.Dispatch(null);

        Assert.Equal(["Save Lazdones"], repository.Calls);
        Assert.Equal(2, logger.Messages.Count);
        Assert.Contains("2 message(s) perdu(s)", logger.Messages[1]);
    }

    private sealed class RecordingRepository : ISystemPowerplayRepository
    {
        public bool Broken { get; set; }
        public List<string> Calls { get; } = [];

        public Task<bool> Save(SystemPowerplay powerplay) => Record($"Save {powerplay.Name}");

        public Task<bool> SaveIfKnown(SystemPowerplay powerplay) => Record($"SaveIfKnown {powerplay.Name}");

        public Task<int> DeleteDailyBefore(DateOnly day) => Task.FromResult(0);

        private Task<bool> Record(string call)
        {
            if (Broken) throw new InvalidOperationException("base injoignable");
            Calls.Add(call);
            return Task.FromResult(true);
        }
    }

    private sealed class RecordingLogger : ILogger<EddnMessageDispatcher>
    {
        public List<string> Messages { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Messages.Add(formatter(state, exception));
    }
}

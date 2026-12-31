using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.EliteDangerous.Eddn.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Eddn.Application.Services;
using Tools.Api.Modules.EliteDangerous.Eddn.Domain;
using Tools.Api.Modules.EliteDangerous.Markets.Domain;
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
         "StarPos":[-70.875,-2.46875,45.75],"SystemGovernment":"$government_Anarchy;","ControllingPower":"Yuri Grom","Powers":["Li Yong-Rui","Pranav Antal","Yuri Grom"],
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
        Assert.True(powerplay.Anarchy);
        Assert.Equal(new DateOnly(2026, 12, 30), powerplay.Day);
        Assert.Equal(DateTimeKind.Utc, powerplay.ObservedAt.Kind);
    }

    [Fact]
    public void Un_systeme_dispute_donne_la_progression_de_chaque_puissance()
    {
        var powerplay = Read(Contested);

        Assert.Null(powerplay.Anarchy);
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
            .AddSingleton<PowerplayChanges>()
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
        Assert.Single(services.GetRequiredService<PowerplayChanges>().TakeAll());
    }

    [Fact]
    public void Seul_le_releve_le_plus_recent_d_un_systeme_part_en_direct_et_une_seule_fois()
    {
        var changes = new PowerplayChanges();
        var latest = Read(Controlled);

        changes.Add(latest);
        changes.Add(latest with { ObservedAt = latest.ObservedAt.AddMinutes(-5), State = "Exploited" });
        changes.Add(Read(Contested));

        Assert.Equal(["Fortified", "Unoccupied"], changes.TakeAll().Select(system => system.State).Order());
        Assert.Empty(changes.TakeAll());
    }

    [Fact]
    public void Le_depart_est_juge_avec_les_regles_de_la_recherche()
    {
        var search = new PowerplaySearch("Yuri Grom", PowerplayObjective.Reinforcement, [], StationService.SearchRescue, false, false);
        var lazdones = Read(Controlled);

        Assert.Equal(OriginVerdict.Suitable, search.Check(new OriginSystem(lazdones, true, "Base")).Verdict);
        Assert.Equal(OriginVerdict.NoService, search.Check(new OriginSystem(lazdones, false, null)).Verdict);
        Assert.Equal(new OriginCheck("Lazdones", OriginVerdict.Fighting, "Base"), search.Check(new OriginSystem(lazdones, false, "Base")));
        Assert.Equal(OriginVerdict.Suitable, (search with { Service = null }).Check(new OriginSystem(lazdones, false, null)).Verdict);
        Assert.Equal(OriginVerdict.Anarchy, (search with { AvoidAnarchy = true }).Check(new OriginSystem(lazdones, true, null)).Verdict);
        Assert.Equal(OriginVerdict.OtherState, (search with { States = ["Exploited"] }).Check(new OriginSystem(lazdones, true, null)).Verdict);
        Assert.Equal(OriginVerdict.OtherObjective, (search with { Power = "Pranav Antal" }).Check(new OriginSystem(lazdones, true, null)).Verdict);
        Assert.Equal(OriginVerdict.Unknown, search.Check(new OriginSystem(Read(Neutral), true, null)).Verdict);
        Assert.Equal(OriginVerdict.Unknown, search.Check(null).Verdict);
        var acquisition = search with { Power = "Pranav Antal", Objective = PowerplayObjective.Acquisition };
        Assert.Equal(OriginVerdict.Suitable, acquisition.Check(new OriginSystem(Read(Contested), true, null)).Verdict);
        Assert.Equal(OriginVerdict.OtherObjective, acquisition.Check(new OriginSystem(lazdones, true, null)).Verdict);
    }

    [Fact]
    public void Une_recherche_refuse_un_etat_inconnu_et_prend_tous_les_etats_par_defaut()
    {
        var search = new PowerplaySearch("Yuri Grom", PowerplayObjective.Undermining, [], null, false, false);
        search.Validate();

        Assert.Equal(["Exploited", "Fortified", "Stronghold"], search.AcceptedStates);
        Assert.Throws<AppException>(() => (search with { States = ["Unoccupied"] }).Validate());
        Assert.Throws<AppException>(() => (search with { Power = " " }).Validate());
        Assert.Throws<AppException>(() => (search with { Objective = (PowerplayObjective)9 }).Validate());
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

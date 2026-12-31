using System.Text.Json;
using Tools.Api.Modules.EliteDangerous.Conflicts.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Conflicts.Application.Services;
using Tools.Api.Modules.EliteDangerous.Conflicts.Domain;
using Tools.Api.Modules.EliteDangerous.Conflicts.Infrastructure;
using Xunit;

namespace Tools.Api.UnitTests.Modules.EliteDangerous;

// Conflit réel, relevé dans HIP 68036 le 31/12/2026.
public sealed class ConflictTests
{
    private const string AtWar = """
        {"event":"FSDJump","timestamp":"2026-12-31T16:41:42Z","StarSystem":"HIP 68036","SystemAddress":354125072763,
         "Conflicts":[{"WarType":"war","Status":"active","Faction1":{"Name":"Selkabere Blue Organisation","Stake":"","WonDays":0},
           "Faction2":{"Name":"Lavigny's Legion","Stake":"Thyrrs Hammer","WonDays":0}}]}
        """;

    private const string AtPeace = """{"event":"FSDJump","timestamp":"2026-12-31T17:00:00Z","SystemAddress":354125072763}""";

    private static readonly DateTime Now = new(2026, 12, 31, 17, 5, 0, DateTimeKind.Utc);

    private static SystemConflicts Read(string json) => EddnConflictHandler.Read(JsonDocument.Parse(json).RootElement)!;

    [Fact]
    public void Un_conflit_donne_ses_factions_et_la_base_en_jeu()
    {
        var conflict = Read(AtWar).Conflicts.Single();

        Assert.Equal(("war", "active"), (conflict.Type, conflict.Status));
        Assert.Equal(["Selkabere Blue Organisation", "Lavigny's Legion"], conflict.Factions);
        Assert.Equal(["Thyrrs Hammer"], conflict.Stakes);
    }

    [Fact]
    public async Task Sans_conflit_seul_un_systeme_connu_est_mis_a_jour_et_un_releve_du_futur_est_ecarte()
    {
        var repository = new RecordingRepository();
        var recorder = new ConflictRecorder(repository);

        await recorder.Record(Read(AtWar), Now);
        await recorder.Record(Read(AtPeace), Now);
        await recorder.Record(Read(AtWar) with { ObservedAt = Now.AddHours(1) }, Now);

        Assert.Equal(["Save 1", "SaveIfKnown 0"], repository.Calls);
    }

    private sealed class RecordingRepository : ISystemConflictRepository
    {
        public List<string> Calls { get; } = [];

        public Task Save(SystemConflicts conflicts)
        {
            Calls.Add($"Save {conflicts.Conflicts.Count}");
            return Task.CompletedTask;
        }

        public Task SaveIfKnown(SystemConflicts conflicts)
        {
            Calls.Add($"SaveIfKnown {conflicts.Conflicts.Count}");
            return Task.CompletedTask;
        }
    }
}

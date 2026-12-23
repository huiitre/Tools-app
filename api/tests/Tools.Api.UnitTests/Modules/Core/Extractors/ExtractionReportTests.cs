using Tools.Api.Modules.Core.Extractors.Application.Data;
using Xunit;

namespace Tools.Api.UnitTests.Modules.Core.Extractors;

public sealed class ExtractionReportTests
{
    private static ExtractionReport Report(ExtractionOutcome outcome, SyncResult? sync) => new("elite_dangerous", outcome, [], [], [], sync);

    [Fact]
    public void Notifie_seulement_quand_les_donnees_sont_en_base()
    {
        Assert.True(Report(ExtractionOutcome.Updated, null).ShouldNotify);
        Assert.True(Report(ExtractionOutcome.Updated, new SyncResult(true, "ok")).ShouldNotify);
        Assert.False(Report(ExtractionOutcome.Updated, new SyncResult(false, "erreur")).ShouldNotify);
        Assert.False(Report(ExtractionOutcome.OutputUnchanged, null).ShouldNotify);
        Assert.False(Report(ExtractionOutcome.Unchanged, null).ShouldNotify);
    }
}

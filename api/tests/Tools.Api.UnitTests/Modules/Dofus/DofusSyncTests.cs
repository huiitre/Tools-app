using System.Text.Json;
using Tools.Api.Modules.Dofus.Sync.Application.Data;
using Tools.Api.Modules.Dofus.Sync.Infrastructure;
using Xunit;

namespace Tools.Api.UnitTests.Modules.Dofus;

public sealed class DofusSyncTests
{
    [Fact]
    public void Le_detail_d_une_etape_reprend_le_format_du_rapport_java()
    {
        var report = new SyncReport("items", "Items", ["a"], [], ["b", "c"]);

        Assert.Equal("AJOUTS:\n + a\n\nMODIFICATIONS: aucune\n\nIGNORÉS:\n ! b\n ! c\n", report.ToDetails());
        Assert.Equal("AJOUTS: aucun\n\nMODIFICATIONS:\n ~ x\n", new SyncReport("jobs", "Jobs", [], ["x"]).ToDetails());
    }

    [Fact]
    public void Un_champ_absent_vaut_zero_ou_une_chaine_vide()
    {
        using var document = JsonDocument.Parse("""{"n": 12, "s": "7", "t": "texte", "z": null, "o": {"a": 1, "b": 2}}""");
        JsonElement? root = document.RootElement;

        Assert.Equal(12, root.Path("n").AsLong());
        Assert.Equal(7, root.Path("s").AsLong());
        Assert.Equal(0, root.Path("absent").AsLong());
        Assert.Equal(0, root.Path("t").AsLong());
        Assert.Equal("12", root.Path("n").AsText());
        Assert.Equal("", root.Path("absent").AsText());
        Assert.Equal("null", root.Path("z").AsText());
        Assert.Equal(0, root.Path("absent").Path("plus").AsLong());
        Assert.Equal([1L, 2L], root.Path("o").Elements().Select(value => ((JsonElement?)value).AsLong()).ToArray());
    }
}

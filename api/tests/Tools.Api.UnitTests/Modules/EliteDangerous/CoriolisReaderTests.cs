using System.Text;
using Tools.Api.Modules.Core.Extractors.Application.Data;
using Tools.Api.Modules.EliteDangerous.Extraction.Application.Data;
using Tools.Api.Modules.EliteDangerous.Extraction.Infrastructure.Coriolis;
using Xunit;

namespace Tools.Api.UnitTests.Modules.EliteDangerous;

public sealed class CoriolisReaderTests
{
    private static ExtractedFile File(string name, string json) => new(name, Encoding.UTF8.GetBytes(json));

    private static readonly ExtractedFile[] Files =
    [
        File("ships/adder.json", """{"adder":{"edID":1}}"""),
        File("ships/ship-slots.json", """{"adder":{"slots":{}}}"""),
        File("modules/internal/cargo_rack.json", """{"cr":[{"id":"01","inconnu":true},{"id":"01"}]}"""),
        File("modifications/blueprints.json", """{"FSD_LongRange":{}}"""),
        File("modifications/modifications.json", """{"mass":{}}""")
    ];

    [Fact]
    public void Files_become_entries_left_untouched_and_duplicates_are_reported()
    {
        var (entries, warnings) = CoriolisReader.ReadEntries(Files);

        Assert.Equal(5, entries.Count);
        var module = entries.Single(entry => entry.Kind == OutfittingKind.Module);
        Assert.Equal("internal/cr/01", module.Key);
        Assert.True(module.Data.GetProperty("inconnu").GetBoolean());
        Assert.Single(warnings);
    }

    [Fact]
    public void Reorganised_archive_is_refused()
    {
        Assert.Throws<FormatException>(() => CoriolisReader.ReadEntries(Files[..3]));
    }
}

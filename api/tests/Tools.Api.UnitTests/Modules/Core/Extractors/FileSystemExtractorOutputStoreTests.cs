using System.Text;
using Microsoft.Extensions.Options;
using Tools.Api.Modules.Core.Extractors.Application;
using Tools.Api.Modules.Core.Extractors.Application.Data;
using Tools.Api.Modules.Core.Extractors.Infrastructure;
using Xunit;

namespace Tools.Api.UnitTests.Modules.Core.Extractors;

public sealed class FileSystemExtractorOutputStoreTests : IDisposable
{
    private readonly string root = Directory.CreateTempSubdirectory("tools-extractors-").FullName;
    private string Sources => Path.Combine(root, "tools_test", "sources");

    private FileSystemExtractorOutputStore Store() =>
        new(Options.Create(new ExtractorsOptions { StorageRoot = root }));

    private static ExtractedFile File(string name, string content) => new(name, Encoding.UTF8.GetBytes(content));

    [Fact]
    public async Task Nouvelle_copie_remplace_l_ancienne_sans_laisser_de_sauvegarde()
    {
        await Store().ReplaceSource("tools_test", new SourceFiles("fdevids", [File("a.csv", "v1"), File("ancien.csv", "x")]));
        await Store().ReplaceSource("tools_test", new SourceFiles("fdevids", [File("a.csv", "v2")]));

        Assert.Equal(["a.csv"], Directory.GetFiles(Path.Combine(Sources, "fdevids")).Select(Path.GetFileName));
        Assert.Equal("v2", System.IO.File.ReadAllText(Path.Combine(Sources, "fdevids", "a.csv")));
        Assert.False(Directory.Exists(Path.Combine(Sources, "fdevids.backup")));
    }

    [Fact]
    public async Task Ecriture_ratee_remet_l_ancienne_copie_en_place()
    {
        await Store().ReplaceSource("tools_test", new SourceFiles("fdevids", [File("a.csv", "v1")]));

        // Un nom qui sort du dossier de l'extracteur est refusé au milieu de l'écriture.
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Store().ReplaceSource("tools_test", new SourceFiles("fdevids", [File("a.csv", "v2"), File("../../../evade.csv", "x")])));

        Assert.Equal("v1", System.IO.File.ReadAllText(Path.Combine(Sources, "fdevids", "a.csv")));
        Assert.False(Directory.Exists(Path.Combine(Sources, "fdevids.backup")));
    }

    public void Dispose() => Directory.Delete(root, recursive: true);
}

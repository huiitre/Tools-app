using Tools.Api.Modules.Core.Extractors.Domain;
using Tools.Api.Modules.Core.Extractors.Infrastructure;
using Xunit;

namespace Tools.Api.UnitTests.Modules.Core.Extractors;

public sealed class ExtractorManifestTests
{
    private static readonly ExtractorManifest Manifest = new(
        "elite_dangerous",
        new DateTime(2026, 12, 23, 3, 0, 0, DateTimeKind.Utc),
        [new SourceVersion("fdevids", "3f2a9c1"), new SourceVersion("edengineer", "2cadd66")],
        [new OutputFile("engineering/items.json", "aa"), new OutputFile("engineering/recipes.json", "bb")]);

    [Fact]
    public void Aucune_source_changee_quand_toutes_les_versions_sont_identiques()
    {
        Assert.Empty(Manifest.ChangedSources([new("fdevids", "3f2a9c1"), new("edengineer", "2cadd66")]));
    }

    [Fact]
    public void Une_version_differente_ou_une_nouvelle_source_compte_comme_changee()
    {
        var changed = Manifest.ChangedSources(
            [new("fdevids", "9e8d7c6"), new("edengineer", "2cadd66"), new("eddiscovery-fixed", "eddiscovery-2026-10")]);

        Assert.Equal(["fdevids", "eddiscovery-fixed"], changed);
    }

    [Fact]
    public void Sorties_identiques_dans_un_autre_ordre_mais_pas_avec_une_empreinte_ou_un_fichier_en_plus()
    {
        Assert.True(Manifest.HasSameOutputs([new("engineering/recipes.json", "bb"), new("engineering/items.json", "aa")]));
        Assert.False(Manifest.HasSameOutputs([new("engineering/items.json", "aa"), new("engineering/recipes.json", "cc")]));
        Assert.False(Manifest.HasSameOutputs(
            [new("engineering/items.json", "aa"), new("engineering/recipes.json", "bb"), new("engineering/engineers.json", "dd")]));
    }

    [Fact]
    public void Passe_planifiee_le_jour_meme_avant_l_heure_sinon_le_lendemain()
    {
        // 4 h à Paris en hiver = 3 h UTC.
        Assert.Equal(
            new DateTime(2026, 12, 23, 3, 0, 0, DateTimeKind.Utc),
            ExtractorSchedulerService.NextRun(new DateTime(2026, 12, 23, 1, 0, 0, DateTimeKind.Utc), 4));
        Assert.Equal(
            new DateTime(2026, 12, 24, 3, 0, 0, DateTimeKind.Utc),
            ExtractorSchedulerService.NextRun(new DateTime(2026, 12, 23, 3, 0, 0, DateTimeKind.Utc), 4));
    }
}

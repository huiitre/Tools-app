using Tools.Api.Modules.Dofus.Almanax.Domain;
using Xunit;

namespace Tools.Api.UnitTests.Modules.Dofus;

public sealed class AlmanaxCalendarTests
{
    private static readonly DateOnly Day = new(2026, 12, 11);

    [Theory]
    [InlineData("11/12/2026", 3)]
    [InlineData("*/*/2026", 3)]
    [InlineData("11/12/*", 2)]
    [InlineData("*/12/*", 1)]
    [InlineData("12/12/*", 0)]
    [InlineData("11/12/2025", 0)]
    public void Un_motif_plus_precis_score_plus_haut(string pattern, int score)
    {
        Assert.Equal(score, AlmanaxCalendar.Score(pattern, Day));
    }

    [Theory]
    [InlineData("11/12")]
    [InlineData("")]
    [InlineData("a/12/*")]
    public void Un_motif_mal_forme_est_une_erreur(string pattern)
    {
        Assert.ThrowsAny<Exception>(() => AlmanaxCalendar.Score(pattern, Day));
    }

    [Fact]
    public void Le_meilleur_almanax_est_le_plus_precis_puis_celui_qui_a_le_moins_de_dates_puis_le_premier()
    {
        AlmanaxEntry Entry(long id, params string[] dates) => new(id, "A" + id, "", dates, 1, 1);

        Assert.Equal(2, AlmanaxCalendar.BestFor(Day, [Entry(1, "*/12/*"), Entry(2, "11/12/*")])!.Id);
        Assert.Equal(4, AlmanaxCalendar.BestFor(Day, [Entry(3, "11/12/*", "01/01/*"), Entry(4, "11/12/*")])!.Id);
        Assert.Equal(5, AlmanaxCalendar.BestFor(Day, [Entry(5, "11/12/*"), Entry(6, "11/12/*")])!.Id);
        Assert.Null(AlmanaxCalendar.BestFor(Day, [Entry(7, "01/01/*"), Entry(8)]));
    }

    [Fact]
    public void Les_balises_de_race_de_monstres_passent_en_gras()
    {
        Assert.Equal("Les <b>Herboricoles</b> et <b>Bouftous</b>.",
            AlmanaxCalendar.ParseDescription("Les {{monsterRace,71::Herboricoles}} et {{monsterRace,3::Bouftous}}."));
    }
}

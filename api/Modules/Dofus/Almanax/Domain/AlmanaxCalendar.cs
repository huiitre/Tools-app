using System.Globalization;
using System.Text.RegularExpressions;

namespace Tools.Api.Modules.Dofus.Almanax.Domain;

// Dates : motifs « jour/mois/année » où chaque partie peut valoir « * ».
public sealed record AlmanaxEntry(long Id, string Name, string Description, IReadOnlyList<string> Dates, long ItemId, long ItemQuantity);

public static partial class AlmanaxCalendar
{
    // Almanax d'un jour : le motif le plus précis gagne (date complète, puis jour et mois, puis mois seul) ;
    // à égalité, celui qui a le moins de motifs, puis le premier lu.
    public static AlmanaxEntry? BestFor(DateOnly date, IReadOnlyList<AlmanaxEntry> entries)
    {
        AlmanaxEntry? best = null;
        var bestScore = 0;
        var bestPatternCount = int.MaxValue;
        foreach (var entry in entries)
        {
            var score = entry.Dates.Select(pattern => Score(pattern, date)).DefaultIfEmpty(0).Max();
            if (score == 0) continue;
            if (score > bestScore || (score == bestScore && entry.Dates.Count < bestPatternCount))
            {
                best = entry;
                bestScore = score;
                bestPatternCount = entry.Dates.Count;
            }
        }
        return best;
    }

    // 3 : jour/mois/année, 2 : jour/mois/*, 1 : */mois/*, 0 : ne correspond pas.
    public static int Score(string pattern, DateOnly date)
    {
        var parts = pattern.Split('/');
        if (string.IsNullOrWhiteSpace(pattern) || parts.Length != 3)
            throw new InvalidOperationException($"Motif de date d'almanax invalide : {pattern}");

        var (day, month, year) = (parts[0], parts[1], parts[2]);
        if (!Matches(day, date.Day) || !Matches(month, date.Month) || !Matches(year, date.Year)) return 0;
        if (year != "*") return 3;
        return day != "*" ? 2 : 1;
    }

    // Les balises de lien du jeu ({{monsterRace,71::Herboricoles}}) deviennent du texte en gras.
    public static string ParseDescription(string raw) => MonsterRaceTag().Replace(raw, "<b>$1</b>");

    private static bool Matches(string part, int value) =>
        part == "*" || int.Parse(part, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture) == value;

    [GeneratedRegex(@"\{\{monsterRace,[0-9]+::([^}]+)\}\}")]
    private static partial Regex MonsterRaceTag();
}

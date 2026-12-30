namespace Tools.Api.Modules.EliteDangerous.Common.Domain;

// Les données partagées sont datées par le poste du joueur. Un relevé daté du futur (horloge déréglée) bloquerait toutes les
// mises à jour suivantes, puisqu'un relevé plus ancien n'écrase jamais un plus récent : il est à écarter.
public static class PlayerClock
{
    private static readonly TimeSpan Tolerance = TimeSpan.FromMinutes(5);

    public static bool IsAhead(DateTime observedAt, DateTime utcNow) => observedAt > utcNow + Tolerance;
}

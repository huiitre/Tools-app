namespace Tools.Api.Modules.EliteDangerous.FleetCarriers.Domain;

// Baisse prévue du solde : l'entretien est prélevé chaque jeudi à 7 h UTC. Recettes des visiteurs et coût des sauts
// (ajouté au prélèvement par le jeu) inconnus, donc non comptés.
public sealed record BalanceProjection(
    long WeeklyUpkeep,
    // Solde du dernier relevé, moins les prélèvements passés depuis.
    long EstimatedBalance,
    int WeeksCovered,
    int ThresholdWeeks,
    bool BelowThreshold,
    DateTime NextChargeAt,
    // Prélèvement qui fait passer sous le seuil ; null si c'est déjà le cas.
    DateTime? ThresholdReachedAt,
    // Premier prélèvement que le solde ne couvre plus.
    DateTime? EmptyAt)
{
    private const DayOfWeek ChargeDay = DayOfWeek.Thursday;
    private const int ChargeHourUtc = 7;
    private static readonly TimeSpan Week = TimeSpan.FromDays(7);

    // Les mêmes semaines en mois et années ; null sous un mois.
    public string? CoveredDuration => UpkeepDuration.Describe(WeeksCovered);
    public string? ThresholdDuration => UpkeepDuration.Describe(ThresholdWeeks);

    public static BalanceProjection Create(CarrierFinance finance, long weeklyUpkeep, int thresholdMonths, DateTime now)
    {
        var nextCharge = NextCharge(now);
        var passedCharges = Math.Max(0, (int)Math.Round((nextCharge - NextCharge(finance.At)) / Week));
        var estimated = finance.Balance - passedCharges * weeklyUpkeep;
        var weeksCovered = estimated > 0 ? (int)(estimated / weeklyUpkeep) : 0;
        var thresholdWeeks = WeeksIn(thresholdMonths);
        var belowThreshold = weeksCovered < thresholdWeeks;

        return new BalanceProjection(
            weeklyUpkeep,
            estimated,
            weeksCovered,
            thresholdWeeks,
            belowThreshold,
            nextCharge,
            belowThreshold ? null : nextCharge + (weeksCovered - thresholdWeeks) * Week,
            nextCharge + weeksCovered * Week);
    }

    // Un mois = 52 semaines / 12.
    public static int WeeksIn(int months) => (int)Math.Ceiling(months * 52 / 12.0);

    // Premier prélèvement strictement après cette date.
    public static DateTime NextCharge(DateTime after)
    {
        var days = ((int)ChargeDay - (int)after.DayOfWeek + 7) % 7;
        var charge = DateTime.SpecifyKind(after.Date.AddDays(days).AddHours(ChargeHourUtc), DateTimeKind.Utc);
        return charge > after ? charge : charge + Week;
    }
}

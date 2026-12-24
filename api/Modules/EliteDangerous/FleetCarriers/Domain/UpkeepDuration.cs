namespace Tools.Api.Modules.EliteDangerous.FleetCarriers.Domain;

public static class UpkeepDuration
{
    // Nombre de semaines en mois et années, arrondi vers le bas ; null sous un mois. Un mois = 52 semaines / 12.
    public static string? Describe(int weeks)
    {
        var halfMonths = weeks * 24 / 52;
        var totalMonths = halfMonths / 2;
        if (totalMonths == 0) return null;
        if (totalMonths < 12) return halfMonths % 2 == 0 ? $"{totalMonths} mois" : $"{totalMonths} mois et demi";

        var years = totalMonths / 12;
        var months = totalMonths % 12;
        var yearsText = years > 1 ? $"{years} ans" : "1 an";
        return months == 0 ? yearsText : $"{yearsText} et {months} mois";
    }
}

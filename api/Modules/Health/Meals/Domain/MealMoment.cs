using Tools.Api.Modules.Core.Common.Application.Exceptions;

namespace Tools.Api.Modules.Health.Meals.Domain;

// Noms identiques à la colonne et au JSON, dans l'ordre de la journée.
public enum MealMoment
{
    MIDI,
    SOIR,
    AUTRE
}

public static class MealMoments
{
    public static MealMoment Parse(string value) =>
        Enum.TryParse<MealMoment>(value, ignoreCase: true, out var moment) && Enum.IsDefined(moment)
            ? moment
            : throw AppException.Validation("MEAL_MOMENT_INVALID", "Le moment doit valoir MIDI, SOIR ou AUTRE");
}

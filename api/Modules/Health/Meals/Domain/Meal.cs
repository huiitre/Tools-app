using Tools.Api.Modules.Core.Common.Application.Exceptions;

namespace Tools.Api.Modules.Health.Meals.Domain;

public sealed class Meal
{
    public const int MaxDescriptionLength = 500;

    public long? Id { get; }

    public DateOnly EatenOn { get; private set; }

    public MealMoment Moment { get; private set; }

    public string Description
    {
        get;
        private set
        {
            var trimmed = value.Trim();
            if (trimmed.Length == 0) throw AppException.Validation("MEAL_DESCRIPTION_REQUIRED", "Le repas est obligatoire");
            if (trimmed.Length > MaxDescriptionLength)
                throw AppException.Validation("MEAL_DESCRIPTION_TOO_LONG", $"Le repas ne doit pas dépasser {MaxDescriptionLength} caractères");
            field = trimmed;
        }
    }

    private Meal(long? id, DateOnly eatenOn, MealMoment moment, string description)
    {
        Id = id;
        EatenOn = eatenOn;
        Moment = moment;
        Description = description;
    }

    public static Meal Rehydrate(long id, DateOnly eatenOn, MealMoment moment, string description)
    {
        return new Meal(id, eatenOn, moment, description);
    }

    public static Meal Create(DateOnly? eatenOn, string? moment, string? description)
    {
        if (eatenOn is null) throw AppException.Validation("MEAL_DATE_REQUIRED", "Le jour du repas est obligatoire");
        if (moment is null) throw AppException.Validation("MEAL_MOMENT_REQUIRED", "Le moment du repas est obligatoire");

        return new Meal(null, eatenOn.Value, MealMoments.Parse(moment), description ?? "");
    }

    // Un champ null est laissé tel quel.
    public void Update(DateOnly? eatenOn, string? moment, string? description)
    {
        if (eatenOn.HasValue) EatenOn = eatenOn.Value;
        if (moment is not null) Moment = MealMoments.Parse(moment);
        if (description is not null) Description = description;
    }
}

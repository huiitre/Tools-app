namespace Tools.Api.Modules.EliteDangerous.Itineraries.Domain;

// Ce que contient chaque étape d'un itinéraire, et donc ce qu'on en affiche.
public static class ItineraryType
{
    public const string Exploration = "exploration";
    public const string Exobiology = "exobiology";
    public const string Travel = "travel";
    public const string Trade = "trade";
    public const string Engineers = "engineers";

    public static bool IsKnown(string type) =>
        type is Exploration or Exobiology or Travel or Trade or Engineers;
}

namespace Tools.Api.Modules.EliteDangerous.Itineraries.Application.Views;

public sealed record ItineraryDetailView(
    Guid Id,
    string Name,
    string Source,
    string RouteData,
    int CurrentSystemIndex,
    List<long> CurrentBodiesDone,
    DateTime CreatedAt,
    DateTime UpdatedAt
);
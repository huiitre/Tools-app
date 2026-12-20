namespace Tools.Api.Modules.EliteDangerous.Itineraries.Application.Views;

public sealed record ItinerarySummaryView(
    Guid Id,
    string Name,
    string Source,
    int CurrentSystemIndex,
    int TotalSystems,
    DateTime CreatedAt,
    DateTime UpdatedAt
);
namespace Tools.Api.Modules.EliteDangerous.Itineraries.Application.Views;

public sealed record ItinerarySummaryView(
    Guid Id,
    string Name,
    string Source,
    string Type,
    int CurrentSystemIndex,
    int TotalSystems,
    DateTime CreatedAt,
    DateTime UpdatedAt
);
namespace Tools.Api.Modules.EliteDangerous.SpanshImports.Infrastructure;

// Champs lus dans l'export de Spansh, noms d'origine. Les stations sont au niveau du système ou de l'un de ses corps.
public sealed record SpanshSystem(
    long Id64,
    string Name,
    SpanshCoordinates Coords,
    string? Government,
    string? PowerState,
    string? ControllingPower,
    string[]? Powers,
    double? PowerStateControlProgress,
    long? PowerStateReinforcement,
    long? PowerStateUndermining,
    SpanshRival[]? PowerConflictProgress,
    SpanshTimestamps? Timestamps,
    SpanshBody[]? Bodies,
    SpanshStation[]? Stations);

public sealed record SpanshCoordinates(double X, double Y, double Z);

public sealed record SpanshRival(string Power, double Progress);

public sealed record SpanshTimestamps(DateTimeOffset? PowerState);

public sealed record SpanshBody(string Name, SpanshStation[]? Stations);

public sealed record SpanshStation(
    long Id,
    string Name,
    string? Type,
    DateTimeOffset UpdateTime,
    double? DistanceToArrival,
    SpanshPads? LandingPads,
    string[]? Services,
    string? ControllingFactionState,
    SpanshMarket? Market);

public sealed record SpanshPads(int? Small, int? Medium, int? Large);

public sealed record SpanshMarket(SpanshCommodity[]? Commodities, DateTimeOffset? UpdateTime);

public sealed record SpanshCommodity(string Symbol, int BuyPrice, int SellPrice, int Supply, int Demand);

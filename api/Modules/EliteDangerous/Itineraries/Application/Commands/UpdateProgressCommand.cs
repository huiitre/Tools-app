namespace Tools.Api.Modules.EliteDangerous.Itineraries.Application.Commands;

public sealed record UpdateProgressCommand(
    int CurrentSystemIndex,
    List<long> CurrentBodiesDone
);
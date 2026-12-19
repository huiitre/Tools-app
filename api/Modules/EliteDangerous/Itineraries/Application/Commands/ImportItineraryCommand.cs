namespace Tools.Api.Modules.EliteDangerous.Itineraries.Application.Commands;

public sealed record ImportItineraryCommand(
    byte[] FileContent,
    string FileName,
    string Source,
    string Name
);
using System.Text.Json;
using System.Text.Json.Serialization;
using Tools.Api.Modules.EliteDangerous.Conflicts.Application.Services;
using Tools.Api.Modules.EliteDangerous.Conflicts.Domain;
using Tools.Api.Modules.EliteDangerous.Eddn.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Eddn.Domain;

namespace Tools.Api.Modules.EliteDangerous.Conflicts.Infrastructure;

// Conflits d'un système, lus dans les messages EDDN d'arrivée d'un joueur : saut, connexion, saut de son fleet carrier.
public sealed class EddnConflictHandler(ConflictRecorder recorder) : IEddnMessageHandler
{
    private static readonly HashSet<string> ArrivalTypes = ["journal/FSDJump", "journal/Location", "journal/CarrierJump"];

    public bool Handles(string messageType) => ArrivalTypes.Contains(messageType);

    public async Task Handle(EddnMessage message)
    {
        if (Read(message.Content) is { } conflicts) await recorder.Record(conflicts, DateTime.UtcNow);
    }

    // Null : système non identifié.
    public static SystemConflicts? Read(JsonElement content)
    {
        var arrival = content.Deserialize<Arrival>();
        if (arrival is not { SystemAddress: { } address, Timestamp: { } timestamp }) return null;

        return new SystemConflicts(address, timestamp.UtcDateTime, (arrival.Conflicts ?? [])
            .Select(conflict => new FactionConflict(
                conflict.WarType,
                conflict.Status,
                [conflict.Faction1.Name, conflict.Faction2.Name],
                new[] { conflict.Faction1.Stake, conflict.Faction2.Stake }.OfType<string>().Where(stake => stake != "").ToList()))
            .ToList());
    }

    // Noms des champs du journal du jeu.
    private sealed record Arrival(
        [property: JsonPropertyName("timestamp")] DateTimeOffset? Timestamp, long? SystemAddress, Conflict[]? Conflicts);

    private sealed record Conflict(string WarType, string Status, Side Faction1, Side Faction2);

    private sealed record Side(string Name, string? Stake);
}

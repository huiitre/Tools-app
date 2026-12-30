using System.Text.Json;
using System.Text.Json.Serialization;
using Tools.Api.Modules.EliteDangerous.Eddn.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Eddn.Domain;
using Tools.Api.Modules.EliteDangerous.Powerplay.Application.Services;
using Tools.Api.Modules.EliteDangerous.Powerplay.Domain;

namespace Tools.Api.Modules.EliteDangerous.Powerplay.Infrastructure;

// Powerplay d'un système, lu dans les messages EDDN d'arrivée d'un joueur : saut, connexion, saut de son fleet carrier.
public sealed class EddnPowerplayHandler(PowerplayRecorder recorder) : IEddnMessageHandler
{
    private static readonly HashSet<string> ArrivalTypes = ["journal/FSDJump", "journal/Location", "journal/CarrierJump"];

    public bool Handles(string messageType) => ArrivalTypes.Contains(messageType);

    public Task Handle(EddnMessage message) =>
        Read(message.Content) is { } powerplay ? recorder.Record(powerplay, DateTime.UtcNow) : Task.CompletedTask;

    // Null : système non identifié.
    public static SystemPowerplay? Read(JsonElement content)
    {
        var arrival = content.Deserialize<Arrival>();
        if (arrival is not { SystemAddress: { } address, StarSystem: { } name, StarPos: [var x, var y, var z], Timestamp: { } timestamp })
        {
            return null;
        }

        return new SystemPowerplay(
            address,
            name,
            x,
            y,
            z,
            timestamp.UtcDateTime,
            arrival.PowerplayState,
            arrival.ControllingPower,
            arrival.Powers ?? [],
            arrival.PowerplayStateControlProgress,
            arrival.PowerplayStateReinforcement,
            arrival.PowerplayStateUndermining,
            (arrival.PowerplayConflictProgress ?? []).DistinctBy(rival => rival.Power).ToDictionary(rival => rival.Power, rival => rival.ConflictProgress));
    }

    // Noms des champs du journal du jeu.
    private sealed record Arrival(
        [property: JsonPropertyName("timestamp")] DateTimeOffset? Timestamp,
        long? SystemAddress,
        string? StarSystem,
        double[]? StarPos,
        string? PowerplayState,
        string? ControllingPower,
        string[]? Powers,
        double? PowerplayStateControlProgress,
        long? PowerplayStateReinforcement,
        long? PowerplayStateUndermining,
        Rival[]? PowerplayConflictProgress);

    private sealed record Rival(string Power, double ConflictProgress);
}

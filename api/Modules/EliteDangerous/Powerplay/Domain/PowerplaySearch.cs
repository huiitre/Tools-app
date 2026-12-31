using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.EliteDangerous.Markets.Domain;

namespace Tools.Api.Modules.EliteDangerous.Powerplay.Domain;

// Systèmes où agir pour une Puissance. States : états acceptés pour un système contrôlé, tous si la liste est vide.
// Service : exigé dans une station du système ; null : aucun. InSpace : cette station n'est pas une base au sol. AvoidAnarchy : écarte les systèmes en anarchie.
public sealed record PowerplaySearch(string Power, PowerplayObjective Objective, IReadOnlyList<string> States, StationService? Service, bool InSpace, bool AvoidAnarchy)
{
    public static readonly IReadOnlyList<string> ControlledStates = ["Exploited", "Fortified", "Stronghold"];

    private const int MaxPowerLength = 50;

    public IReadOnlyList<string> AcceptedStates => States.Count == 0 ? ControlledStates : States;

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Power) || Power.Length > MaxPowerLength) throw Invalid("La Puissance est obligatoire.");
        if (!Enum.IsDefined(Objective)) throw Invalid("Objectif inconnu.");
        if (Service is { } service && !Enum.IsDefined(service)) throw Invalid("Service de station inconnu.");
        if (States.Except(ControlledStates).Any()) throw Invalid("État de système inconnu.");
    }

    // Mêmes règles que la recherche des systèmes les plus proches. Null : système sans relevé.
    public OriginCheck Check(OriginSystem? origin)
    {
        var verdict = Judge(origin);
        return new OriginCheck(origin?.System.Name, verdict, verdict == OriginVerdict.Fighting ? origin?.FightingStation : null);
    }

    private OriginVerdict Judge(OriginSystem? origin)
    {
        if (origin?.System is not { State: { } state } system) return OriginVerdict.Unknown;
        if (!Matches(system)) return OriginVerdict.OtherObjective;
        if (Objective != PowerplayObjective.Acquisition && !AcceptedStates.Contains(state)) return OriginVerdict.OtherState;
        if (AvoidAnarchy && system.Anarchy == true) return OriginVerdict.Anarchy;
        if (Service is null || origin.HasUsableStation) return OriginVerdict.Suitable;
        return origin.FightingStation is null ? OriginVerdict.NoService : OriginVerdict.Fighting;
    }

    private bool Matches(SystemPowerplay system) => Objective switch
    {
        PowerplayObjective.Acquisition => system.State == "Unoccupied" && system.Powers.Contains(Power),
        PowerplayObjective.Reinforcement => system.ControllingPower == Power,
        _ => system.ControllingPower is not null && system.ControllingPower != Power,
    };

    private static AppException Invalid(string message) => AppException.Validation("POWERPLAY_SEARCH_INVALID", message);
}

namespace Tools.Api.Modules.EliteDangerous.Powerplay.Domain;

// Ce qu'un joueur vient faire pour sa Puissance : gagner un système inoccupé, renforcer un des siens, saper celui d'une autre.
public enum PowerplayObjective
{
    Acquisition,
    Reinforcement,
    Undermining,
}

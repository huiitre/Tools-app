namespace Tools.Api.Modules.EliteDangerous.FrenchNames.Domain;

// Nom français d'un objet ou d'un module, tel que le jeu l'écrit. Symbol : symbole du journal en minuscules (« carbon »).
public sealed record FrenchName(string Symbol, string Name);

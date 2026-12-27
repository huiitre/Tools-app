namespace Tools.Api.Modules.EliteDangerous.Engineering.Domain;

// Courtier en matériaux le plus proche pour une famille. Distance en al, DistanceToArrival en secondes-lumière depuis l'étoile.
public sealed record NearestTrader(string Family, string Station, string System, double Distance, double DistanceToArrival);

namespace Tools.Api.Modules.EliteDangerous.Engineering.Domain;

// Ce qui peut être à bord d'un vaisseau : matériau ou marchandise. Grade : null pour une marchandise.
public sealed record StoredItem(string Symbol, string Name, string? NameFr, string Family, int? Grade);

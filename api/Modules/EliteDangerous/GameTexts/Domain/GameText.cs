namespace Tools.Api.Modules.EliteDangerous.GameTexts.Domain;

// Texte du jeu dans une langue. Key : code du journal en minuscules (« carbon »), ou clé d'une liste de Tools (« planet.icy body »).
public sealed record GameText(string Key, string Text);

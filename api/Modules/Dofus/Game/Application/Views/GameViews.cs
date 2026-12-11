namespace Tools.Api.Modules.Dofus.Game.Application.Views;

// Une version du jeu (Dofus 3, Dofus Retro) : toutes les données Dofus sont rangées par version.
public sealed record GameVersionView(int Id, string Name, string Code);

// Un serveur de jeu d'une version : les prix HDV sont rangés par serveur.
public sealed record GameServerView(int Id, int GameVersionId, string Name, string Code);

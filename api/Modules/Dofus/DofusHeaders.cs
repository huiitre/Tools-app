namespace Tools.Api.Modules.Dofus;

// En-têtes posés par le front sur chaque appel Dofus : version et serveur choisis dans le sélecteur.
public static class DofusHeaders
{
    public const string GameVersionId = "X-Game-Version-Id";

    // Orthographe d'origine de l'API Java, conservée : le front l'envoie ainsi.
    public const string GameServerId = "X-Game-Serve-Id";
}

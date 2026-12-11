using Tools.Api.Modules.Core.Common.Application.Exceptions;

namespace Tools.Api.Modules.Dofus.Catalogue.Application.Usecases;

public static class CatalogueErrors
{
    public static AppException GameServerNotFound() =>
        AppException.Validation("GAME_SERVER_NOT_FOUND", "Serveur invalide ou version introuvable");
}

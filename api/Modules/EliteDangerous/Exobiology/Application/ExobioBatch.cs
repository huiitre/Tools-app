using Tools.Api.Modules.Core.Common.Application.Exceptions;

namespace Tools.Api.Modules.EliteDangerous.Exobiology.Application;

// Taille d'un envoi : Tools découpe l'historique en lots d'au plus 500 lignes.
public static class ExobioBatch
{
    public const int MaxSize = 1000;

    public static void EnsureSize(int count)
    {
        if (count > MaxSize) throw AppException.Validation("EXOBIO_BATCH_TOO_LARGE", $"Un envoi contient au plus {MaxSize} lignes.");
    }
}

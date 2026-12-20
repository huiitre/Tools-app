using Tools.Api.Modules.Core.Common.Application.Exceptions;

namespace Tools.Api.Modules.EliteDangerous.Exobiology.Domain;

// Commandant du jeu (événement Commander) : un compte Tools peut en jouer plusieurs. Le FID l'identifie, le nom peut changer.
public sealed record Commander(string Fid, string Name)
{
    public static Commander Create(string fid, string name)
    {
        if (string.IsNullOrWhiteSpace(fid)) throw AppException.Validation("EXOBIO_COMMANDER_REQUIRED", "L'identifiant du commandant est obligatoire.");
        if (string.IsNullOrWhiteSpace(name)) throw AppException.Validation("EXOBIO_COMMANDER_REQUIRED", "Le nom du commandant est obligatoire.");

        return new Commander(fid, name);
    }
}

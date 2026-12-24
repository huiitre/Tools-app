using Tools.Api.Modules.EliteDangerous.Engineering.Domain;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Application.Ports;

public interface ICraftWishRepository
{
    Task<List<CraftWish>> FindAllByUserId(long userId);

    // Remplace la quantité voulue ; 0 retire la recette. Faux si le commandant n'appartient pas à l'utilisateur.
    Task<bool> Save(long userId, CraftWish wish);
}

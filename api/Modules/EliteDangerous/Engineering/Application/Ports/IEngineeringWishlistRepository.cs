using Tools.Api.Modules.EliteDangerous.Engineering.Domain;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Application.Ports;

public interface IEngineeringWishlistRepository
{
    Task<List<WishlistLine>> FindAllByUserId(long userId);

    // Null si le commandant n'appartient pas à l'utilisateur.
    Task<WishlistLine?> Add(long userId, NewWishlistLine line);

    // Faux si la ligne n'existe pas ou n'appartient pas à l'utilisateur.
    Task<bool> Delete(long userId, long lineId);
}

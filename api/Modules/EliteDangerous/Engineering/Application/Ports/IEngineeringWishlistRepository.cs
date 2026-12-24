using Tools.Api.Modules.EliteDangerous.Engineering.Domain;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Application.Ports;

public interface IEngineeringWishlistRepository
{
    Task<List<WishlistLine>> FindAllByUserId(long userId);

    // Null si le commandant n'appartient pas à l'utilisateur.
    Task<WishlistLine?> Add(long userId, NewWishlistLine line);

    // Les lignes données remplacent celles de ces emplacements du projet. Dans la transaction en cours.
    Task ReplaceBuildLines(long userId, long buildId, IReadOnlyList<string> slots, IReadOnlyList<NewWishlistLine> lines);

    // Enregistre le plan, les essais et l'expérimental. Faux si la ligne n'existe pas ou n'appartient pas à l'utilisateur.
    Task<bool> Update(long userId, WishlistLine line);

    // Faux si la ligne n'existe pas ou n'appartient pas à l'utilisateur.
    Task<bool> Delete(long userId, long lineId);
}

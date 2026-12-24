using Tools.Api.Modules.EliteDangerous.Outfitting.Domain;

namespace Tools.Api.Modules.EliteDangerous.Outfitting.Application.Ports;

public interface IShipBuildRepository
{
    Task<List<ShipBuild>> FindAllByUserId(long userId);

    // Null si le projet n'existe pas ou n'appartient pas à l'utilisateur.
    Task<ShipBuild?> FindById(long userId, long buildId);

    // Dans la transaction en cours. Null si le commandant n'appartient pas à l'utilisateur.
    Task<ShipBuild?> Add(long userId, NewShipBuild build);

    // Enregistre le nom et l'équipement, dans la transaction en cours. Null si le projet n'existe pas ou n'appartient pas à l'utilisateur.
    Task<ShipBuild?> Update(long userId, long buildId, string name, List<BuildModule> modules);

    // Faux si le projet n'existe pas ou n'appartient pas à l'utilisateur. Ses lignes de wishlist partent avec lui.
    Task<bool> Delete(long userId, long buildId);
}

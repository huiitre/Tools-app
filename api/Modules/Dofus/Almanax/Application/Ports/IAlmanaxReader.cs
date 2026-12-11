using Tools.Api.Modules.Dofus.Almanax.Domain;
using Tools.Api.Modules.Dofus.Items.Application.Views;

namespace Tools.Api.Modules.Dofus.Almanax.Application.Ports;

public interface IAlmanaxReader
{
    // Dans l'ordre de la table : il départage deux almanax à égalité.
    Task<List<AlmanaxEntry>> FindAll();

    Task<bool> Exists(long almanaxId);

    // Objets Dofus 3 avec images et zones de farm, par identifiant.
    Task<Dictionary<long, ItemView>> FindDofus3Items(IReadOnlyCollection<long> itemIds);
}

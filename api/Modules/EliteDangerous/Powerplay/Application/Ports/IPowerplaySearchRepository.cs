using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Tools.Api.Modules.EliteDangerous.Powerplay.Domain;

namespace Tools.Api.Modules.EliteDangerous.Powerplay.Application.Ports;

// Lecture du dernier état Powerplay connu des systèmes.
public interface IPowerplaySearchRepository
{
    // Position d'un système habité, sans tenir compte de la casse ni des espaces ; null s'il est inconnu.
    Task<GalacticPosition?> FindPosition(string systemName);

    // Même souplesse sur le nom ; null si le système n'a jamais été relevé.
    Task<SystemPowerplay?> FindByName(string systemName);

    // Système à cette position, avec ce que valent ses stations pour la recherche ; null s'il n'a jamais été relevé.
    Task<OriginSystem?> FindOrigin(PowerplaySearch search, GalacticPosition position);

    // Du plus proche au plus lointain.
    Task<List<SystemPowerplay>> FindNearest(PowerplaySearch search, GalacticPosition from, int limit);
}

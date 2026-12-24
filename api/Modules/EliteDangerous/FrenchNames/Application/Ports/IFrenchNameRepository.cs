using Tools.Api.Modules.EliteDangerous.FrenchNames.Domain;

namespace Tools.Api.Modules.EliteDangerous.FrenchNames.Application.Ports;

public interface IFrenchNameRepository
{
    // Complète les seuls noms encore absents ; un symbole inconnu est ignoré. Rend le nombre de noms ajoutés.
    Task<int> FillMissing(IReadOnlyCollection<FrenchName> names);
}

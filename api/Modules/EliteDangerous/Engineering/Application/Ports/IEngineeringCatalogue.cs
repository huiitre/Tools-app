using Tools.Api.Modules.EliteDangerous.Engineering.Domain;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Application.Ports;

// Lecture des données de référence utiles à l'ingénierie (plans, modules de vaisseau).
public interface IEngineeringCatalogue
{
    Task<List<Blueprint>> FindShipBlueprints();

    // Un module par symbole ; un symbole inconnu est absent du résultat.
    Task<List<ModuleInfo>> FindModules(IReadOnlyCollection<string> symbols);
}

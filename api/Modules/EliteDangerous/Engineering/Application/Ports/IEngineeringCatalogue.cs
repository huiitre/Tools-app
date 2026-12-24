using Tools.Api.Modules.EliteDangerous.Engineering.Domain;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Application.Ports;

// Lecture des données de référence utiles à l'ingénierie (plans, modules de vaisseau).
public interface IEngineeringCatalogue
{
    Task<List<Blueprint>> FindShipBlueprints();

    // Recettes hors modules de vaisseau : à pied, synthèse, courtiers en technologie.
    Task<List<CraftRecipe>> FindCraftRecipes();

    // Matériaux de vaisseau gradés, avec leur catégorie chez le courtier.
    Task<List<TraderMaterial>> FindTraderMaterials();

    // Ingénieurs du jeu, avec leur position et leurs conditions.
    Task<List<Engineer>> FindEngineers();

    // Un module par symbole ; un symbole inconnu est absent du résultat.
    Task<List<ModuleInfo>> FindModules(IReadOnlyCollection<string> symbols);
}

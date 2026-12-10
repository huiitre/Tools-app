using Tools.Api.Modules.Dofus.Catalogue.Application.Views;
using Tools.Api.Modules.Dofus.Items.Application.Views;

namespace Tools.Api.Modules.Dofus.Catalogue.Application.Ports;

public interface ICatalogueRepository
{
    // Une page d'objets de la version, avec images et zones de farm.
    Task<List<ItemView>> Search(CatalogueSearchQuery query, int gameVersionId, string gameVersionCode);

    Task<long> Count(string? q, int gameVersionId);

    // Ingrédients de la recette d'un objet, vide si l'objet n'a pas de recette.
    Task<List<ItemView>> FindRecipeIngredients(long itemId, string gameVersionCode);
}

using Tools.Api.Modules.Dofus.Catalogue.Application.Views;

namespace Tools.Api.Modules.Dofus.Catalogue.Application;

// Colonnes du tableau du catalogue, dans l'ordre d'affichage.
public static class CatalogueColumns
{
    public static readonly List<CatalogueColumnView> All =
    [
        new("id", "ID", "Identifiant interne de l'objet", false, true, true, 70, 70, 90),
        new("asset_id", "Asset ID", "Identifiant asset Dofus", false, true, true, 80, 80, 100),
        new("type", "Type", "Type d'objet", true, true, true, 110, 100, 140),
        new("name", "Nom", "Nom de l'objet", true, false, true, 220, 160, 300),
        new("level", "Niveau", "Niveau de l'objet", true, false, true, 60, 60, 80),
        new("quantity", "Qté", "Quantité requise", true, false, false, 50, 40, 60),
        new("description", "Description", "Description de l'objet", true, true, false, 360, 220, 800),
        new("user_price", "Mon prix", "Prix défini par l'utilisateur", true, true, false, 120, 110, 140),
        new("community_average_price", "Prix commu", "Prix moyen communautaire", true, true, false, 80, 70, 90),
        new("last_updated_price", "Dernier prix", "Dernier prix enregistré", true, true, false, 80, 70, 90),
        new("craft_user_price", "Craft (moi)", "Coût de craft basé sur mes prix", true, true, false, 90, 80, 100),
        new("craft_community_price", "Craft (commu)", "Coût de craft basé sur les prix communautaires", true, true, false, 90, 80, 100),
        new("craft_last_price", "Craft (dernier)", "Coût de craft basé sur les derniers prix", true, true, false, 90, 80, 100),
        new("craft_calculated_price", "Craft calculé", "Meilleur coût de craft disponible", true, true, false, 90, 80, 100),
    ];
}

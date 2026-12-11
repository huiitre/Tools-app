using Tools.Api.Modules.Dofus.ItemTypes.Application.Views;

namespace Tools.Api.Modules.Dofus.Items.Application.Views;

// Un objet sans sa description ni ses zones de farm : ce qu'il faut pour l'afficher dans une liste.
public sealed record ItemLightView(
    long Id,
    string Name,
    long Level,
    long GameVersionId,
    long AssetId,
    ItemTypeView ItemType,
    List<ItemImageView> Images);

// Resolution : X1 ou X2, tel qu'en base.
public sealed record ItemImageView(long Id, long ItemId, string Resolution, long IconId, string Url);

// Un objet complet tel qu'affiché par le catalogue et les recettes.
// ParentItemId et Quantity : renseignés seulement pour un ingrédient de recette.
// FarmZones : null quand aucun monstre ne lâche l'objet.
public sealed record ItemView(
    long Id,
    string Name,
    string? Description,
    bool HasRecipe,
    long AssetId,
    long GameVersionId,
    long Level,
    ItemTypeView Type,
    List<ItemImageView> Images,
    long? ParentItemId,
    long? Quantity,
    List<FarmZoneView>? FarmZones);

// Primary : la sous-zone où le plus de monstres lâchent l'objet.
public sealed record FarmZoneView(AreaView Area, SubareaView Subarea, List<MonsterView> Monsters, bool Primary);

public sealed record AreaView(long Id, long AssetId, string Name);

public sealed record SubareaView(long Id, long AreaId, long AssetId, string Name);

public sealed record MonsterView(long Id, string Name, List<MonsterImageView> Images, bool Boss);

public sealed record MonsterImageView(long Id, long MonsterId, string Resolution, long IconId, string Url);

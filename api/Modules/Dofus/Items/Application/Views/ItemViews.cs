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

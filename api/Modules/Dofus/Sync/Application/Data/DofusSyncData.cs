namespace Tools.Api.Modules.Dofus.Sync.Application.Data;

// Données du jeu lues dans les fichiers de l'extracteur ; les identifiants sont ceux du jeu (asset_id).

public sealed record ItemTypeSyncData(long AssetId, string Name, long CategoryId);

public sealed record DofusItemSyncData(long AssetId, string Name, long Level, string Description, long ItemTypeId, long IconId);

// ItemId et ItemQuantity : offrande demandée, absente quand l'objectif de quête est introuvable.
public sealed record AlmanaxSyncData(long AssetId, string Name, string Description, List<string> Dates, long? ItemId, long? ItemQuantity);

public sealed record RecipeSyncData(long ItemId, long IngredientId, long Quantity);

public sealed record AreaSyncData(long AssetId, string Name);

public sealed record SubareaSyncData(long AssetId, long AreaId, string Name);

public sealed record MonsterSyncData(long AssetId, string Name, long IconId, List<long> SubareaIds, List<long> ItemIds, bool Boss);

// Têtes de classe : une image par sexe.
public sealed record BreedSyncData(long AssetId, string Name, long MaleHeadIconId, long FemaleHeadIconId);

public sealed record JobSyncData(long AssetId, string Name, long IconId);

// Présence des deux résolutions d'une image sur le CDN des assets.
public sealed record ImageAvailability(bool X1, bool X2);

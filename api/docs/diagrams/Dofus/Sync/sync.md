# Dofus / Sync

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  DofusSyncController["DofusSyncController"]
  end
  subgraph Application
  AlmanaxSyncData["AlmanaxSyncData"]
  AreaSyncData["AreaSyncData"]
  BreedImage["BreedImage"]
  BreedSyncData["BreedSyncData"]
  DofusCatalogueSync["DofusCatalogueSync"]
  DofusItemSyncData["DofusItemSyncData"]
  DofusSyncResult["DofusSyncResult"]
  IDofus3SyncDataProvider(["IDofus3SyncDataProvider"])
  IDofusImageChecker(["IDofusImageChecker"])
  IDofusSyncDataProvider(["IDofusSyncDataProvider"])
  IDofusSyncRepository(["IDofusSyncRepository"])
  IRetroSyncDataProvider(["IRetroSyncDataProvider"])
  ImageAvailability["ImageAvailability"]
  ImageLink["ImageLink"]
  ItemTypeSyncData["ItemTypeSyncData"]
  JobSyncData["JobSyncData"]
  MonsterLinks["MonsterLinks"]
  MonsterSyncData["MonsterSyncData"]
  NewWorkshopIngredient["NewWorkshopIngredient"]
  RecipeLink["RecipeLink"]
  RecipeSyncData["RecipeSyncData"]
  SubareaSyncData["SubareaSyncData"]
  SyncAlmanaxRow["SyncAlmanaxRow"]
  SyncAreaRow["SyncAreaRow"]
  SyncBreedRow["SyncBreedRow"]
  SyncDofusDataUseCase["SyncDofusDataUseCase"]
  SyncItemRow["SyncItemRow"]
  SyncItemTypeRow["SyncItemTypeRow"]
  SyncJobRow["SyncJobRow"]
  SyncMonsterRow["SyncMonsterRow"]
  SyncReport["SyncReport"]
  SyncSubareaRow["SyncSubareaRow"]
  WorkshopIngredientRow["WorkshopIngredientRow"]
  WorkshopItemRef["WorkshopItemRef"]
  WorkshopRecipeAligner["WorkshopRecipeAligner"]
  end
  subgraph Infrastructure
  CdnDofusImageChecker["CdnDofusImageChecker"]
  Dofus3AssetsSyncDataProvider["Dofus3AssetsSyncDataProvider"]
  DofusAssetsReader["DofusAssetsReader"]
  JsonNodes["JsonNodes"]
  PostgresDofusSyncRepository["PostgresDofusSyncRepository"]
  RetroAssetsSyncDataProvider["RetroAssetsSyncDataProvider"]
  end
  CdnDofusImageChecker --> DofusAssetsReader
  CdnDofusImageChecker -.-> IDofusImageChecker
  Dofus3AssetsSyncDataProvider --> DofusAssetsReader
  Dofus3AssetsSyncDataProvider -.-> IDofus3SyncDataProvider
  DofusCatalogueSync --> IDofusImageChecker
  DofusCatalogueSync --> IDofusSyncRepository
  DofusSyncController --> SyncDofusDataUseCase
  IDofus3SyncDataProvider -.-> IDofusSyncDataProvider
  IRetroSyncDataProvider -.-> IDofusSyncDataProvider
  PostgresDofusSyncRepository -.-> IDofusSyncRepository
  RetroAssetsSyncDataProvider --> DofusAssetsReader
  RetroAssetsSyncDataProvider -.-> IRetroSyncDataProvider
  SyncDofusDataUseCase --> DofusCatalogueSync
  SyncDofusDataUseCase --> IDofus3SyncDataProvider
  SyncDofusDataUseCase --> IRetroSyncDataProvider
  SyncDofusDataUseCase --> WorkshopRecipeAligner
  WorkshopRecipeAligner --> IDofusSyncRepository
```

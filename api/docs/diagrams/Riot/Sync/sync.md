# Riot / Sync

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  ValorantSyncController["ValorantSyncController"]
  end
  subgraph Application
  IValorantBundleDataProvider(["IValorantBundleDataProvider"])
  IValorantBundleSyncRepository(["IValorantBundleSyncRepository"])
  IValorantContentTierDataProvider(["IValorantContentTierDataProvider"])
  IValorantContentTierSyncRepository(["IValorantContentTierSyncRepository"])
  IValorantSkinChromaSyncRepository(["IValorantSkinChromaSyncRepository"])
  IValorantSkinDataProvider(["IValorantSkinDataProvider"])
  IValorantSkinLevelSyncRepository(["IValorantSkinLevelSyncRepository"])
  IValorantSkinSyncRepository(["IValorantSkinSyncRepository"])
  IValorantWeaponDataProvider(["IValorantWeaponDataProvider"])
  IValorantWeaponSyncRepository(["IValorantWeaponSyncRepository"])
  SyncValorantUseCase["SyncValorantUseCase"]
  ValorantBundleSyncData["ValorantBundleSyncData"]
  ValorantBundleSynchronizer["ValorantBundleSynchronizer"]
  ValorantContentTierSyncData["ValorantContentTierSyncData"]
  ValorantContentTierSynchronizer["ValorantContentTierSynchronizer"]
  ValorantGlobalSyncReport["ValorantGlobalSyncReport"]
  ValorantSkinChromaSyncData["ValorantSkinChromaSyncData"]
  ValorantSkinLevelSyncData["ValorantSkinLevelSyncData"]
  ValorantSkinSyncData["ValorantSkinSyncData"]
  ValorantSkinSynchronizer["ValorantSkinSynchronizer"]
  ValorantSyncReport["ValorantSyncReport"]
  ValorantWeaponSyncData["ValorantWeaponSyncData"]
  ValorantWeaponSyncResult["ValorantWeaponSyncResult"]
  ValorantWeaponSynchronizer["ValorantWeaponSynchronizer"]
  end
  subgraph Infrastructure
  PostgresValorantBundleSyncRepository["PostgresValorantBundleSyncRepository"]
  PostgresValorantContentTierSyncRepository["PostgresValorantContentTierSyncRepository"]
  PostgresValorantSkinChromaSyncRepository["PostgresValorantSkinChromaSyncRepository"]
  PostgresValorantSkinLevelSyncRepository["PostgresValorantSkinLevelSyncRepository"]
  PostgresValorantSkinSyncRepository["PostgresValorantSkinSyncRepository"]
  PostgresValorantWeaponSyncRepository["PostgresValorantWeaponSyncRepository"]
  ValorantAssetsBundleDataProvider["ValorantAssetsBundleDataProvider"]
  ValorantAssetsContentTierDataProvider["ValorantAssetsContentTierDataProvider"]
  ValorantAssetsSkinDataProvider["ValorantAssetsSkinDataProvider"]
  ValorantAssetsWeaponDataProvider["ValorantAssetsWeaponDataProvider"]
  end
  PostgresValorantBundleSyncRepository -.-> IValorantBundleSyncRepository
  PostgresValorantContentTierSyncRepository -.-> IValorantContentTierSyncRepository
  PostgresValorantSkinChromaSyncRepository -.-> IValorantSkinChromaSyncRepository
  PostgresValorantSkinLevelSyncRepository -.-> IValorantSkinLevelSyncRepository
  PostgresValorantSkinSyncRepository -.-> IValorantSkinSyncRepository
  PostgresValorantWeaponSyncRepository -.-> IValorantWeaponSyncRepository
  SyncValorantUseCase --> ValorantBundleSynchronizer
  SyncValorantUseCase --> ValorantContentTierSynchronizer
  SyncValorantUseCase --> ValorantSkinSynchronizer
  SyncValorantUseCase --> ValorantWeaponSynchronizer
  ValorantAssetsBundleDataProvider -.-> IValorantBundleDataProvider
  ValorantAssetsContentTierDataProvider -.-> IValorantContentTierDataProvider
  ValorantAssetsSkinDataProvider -.-> IValorantSkinDataProvider
  ValorantAssetsWeaponDataProvider -.-> IValorantWeaponDataProvider
  ValorantBundleSynchronizer --> IValorantBundleDataProvider
  ValorantBundleSynchronizer --> IValorantBundleSyncRepository
  ValorantContentTierSynchronizer --> IValorantContentTierDataProvider
  ValorantContentTierSynchronizer --> IValorantContentTierSyncRepository
  ValorantGlobalSyncReport --> ValorantSyncReport
  ValorantSkinSynchronizer --> IValorantSkinChromaSyncRepository
  ValorantSkinSynchronizer --> IValorantSkinDataProvider
  ValorantSkinSynchronizer --> IValorantSkinLevelSyncRepository
  ValorantSkinSynchronizer --> IValorantSkinSyncRepository
  ValorantSyncController --> SyncValorantUseCase
  ValorantWeaponSyncResult --> ValorantSyncReport
  ValorantWeaponSynchronizer --> IValorantWeaponDataProvider
  ValorantWeaponSynchronizer --> IValorantWeaponSyncRepository
```

# Palworld / Sync

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  PalworldSyncController["PalworldSyncController"]
  end
  subgraph Application
  BreedingExceptionSyncData["BreedingExceptionSyncData"]
  BreedingExceptionSyncReport["BreedingExceptionSyncReport"]
  ElementRef["ElementRef"]
  ElementSyncData["ElementSyncData"]
  IPalworldCatalogueSyncRepository(["IPalworldCatalogueSyncRepository"])
  IPalworldSyncDataProvider(["IPalworldSyncDataProvider"])
  ItemSyncData["ItemSyncData"]
  MerchantOfferSyncData["MerchantOfferSyncData"]
  MerchantSyncData["MerchantSyncData"]
  MerchantSyncReport["MerchantSyncReport"]
  PalActiveSkillSyncData["PalActiveSkillSyncData"]
  PalDropSyncData["PalDropSyncData"]
  PalElementSyncData["PalElementSyncData"]
  PalPassiveSkillSyncData["PalPassiveSkillSyncData"]
  PalRef["PalRef"]
  PalSyncData["PalSyncData"]
  PalWorkSuitabilitySyncData["PalWorkSuitabilitySyncData"]
  PalworldGlobalSyncReport["PalworldGlobalSyncReport"]
  PalworldSyncReport["PalworldSyncReport"]
  PassiveSkillSyncData["PassiveSkillSyncData"]
  SkillRef["SkillRef"]
  SkillSyncData["SkillSyncData"]
  SyncPalworldUseCase["SyncPalworldUseCase"]
  WorkPriorityRef["WorkPriorityRef"]
  WorkPrioritySyncData["WorkPrioritySyncData"]
  WorkSuitabilityRef["WorkSuitabilityRef"]
  WorkSuitabilitySyncData["WorkSuitabilitySyncData"]
  end
  subgraph Domain
  WorkSuitabilityMaxLevelCalculator["WorkSuitabilityMaxLevelCalculator"]
  end
  subgraph Infrastructure
  PalworldAssetsSyncDataProvider["PalworldAssetsSyncDataProvider"]
  PostgresPalworldCatalogueSyncRepository["PostgresPalworldCatalogueSyncRepository"]
  end
  PalworldAssetsSyncDataProvider -.-> IPalworldSyncDataProvider
  PalworldAssetsSyncDataProvider --> WorkSuitabilityMaxLevelCalculator
  PalworldGlobalSyncReport --> BreedingExceptionSyncReport
  PalworldGlobalSyncReport --> MerchantSyncReport
  PalworldGlobalSyncReport --> PalworldSyncReport
  PalworldSyncController --> SyncPalworldUseCase
  PostgresPalworldCatalogueSyncRepository -.-> IPalworldCatalogueSyncRepository
  SyncPalworldUseCase --> IPalworldCatalogueSyncRepository
  SyncPalworldUseCase --> IPalworldSyncDataProvider
```

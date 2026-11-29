# Palworld / TierList

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  PalworldTierListController["PalworldTierListController"]
  end
  subgraph Application
  GetTierListUseCase["GetTierListUseCase"]
  IPalTierRankingRepository(["IPalTierRankingRepository"])
  ITierListDataProvider(["ITierListDataProvider"])
  PalTierRankingRecord["PalTierRankingRecord"]
  SyncTierListUseCase["SyncTierListUseCase"]
  TierEntryData["TierEntryData"]
  TierGroupView["TierGroupView"]
  TierListSourceData["TierListSourceData"]
  TierListSyncReport["TierListSyncReport"]
  end
  subgraph Infrastructure
  PostgresPalTierRankingRepository["PostgresPalTierRankingRepository"]
  TierListAssetsDataProvider["TierListAssetsDataProvider"]
  end
  GetTierListUseCase --> IPalTierRankingRepository
  PalworldTierListController --> GetTierListUseCase
  PalworldTierListController --> SyncTierListUseCase
  PostgresPalTierRankingRepository -.-> IPalTierRankingRepository
  SyncTierListUseCase --> IPalTierRankingRepository
  SyncTierListUseCase --> ITierListDataProvider
  TierListAssetsDataProvider -.-> ITierListDataProvider
```

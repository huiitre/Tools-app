# Dofus / Items

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  DofusItemsController["DofusItemsController"]
  end
  subgraph Application
  AreaView["AreaView"]
  FarmZoneView["FarmZoneView"]
  GetItemsMetadataUseCase["GetItemsMetadataUseCase"]
  IItemRepository(["IItemRepository"])
  ItemImageView["ItemImageView"]
  ItemLightView["ItemLightView"]
  ItemView["ItemView"]
  MonsterImageView["MonsterImageView"]
  MonsterView["MonsterView"]
  SubareaView["SubareaView"]
  end
  subgraph Infrastructure
  ItemDetailsLoader["ItemDetailsLoader"]
  ItemRows["ItemRows"]
  JavaHashMapOrder["JavaHashMapOrder"]
  PostgresItemRepository["PostgresItemRepository"]
  end
  DofusItemsController --> GetItemsMetadataUseCase
  FarmZoneView --> AreaView
  FarmZoneView --> SubareaView
  GetItemsMetadataUseCase --> IItemRepository
  PostgresItemRepository -.-> IItemRepository
```

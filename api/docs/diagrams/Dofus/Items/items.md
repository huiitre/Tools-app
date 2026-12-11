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
  GetItemPricesUseCase["GetItemPricesUseCase"]
  GetItemsMetadataUseCase["GetItemsMetadataUseCase"]
  IItemPriceRepository(["IItemPriceRepository"])
  IItemRepository(["IItemRepository"])
  ItemImageView["ItemImageView"]
  ItemLightView["ItemLightView"]
  ItemPriceUpdate["ItemPriceUpdate"]
  ItemPriceView["ItemPriceView"]
  ItemView["ItemView"]
  MonsterImageView["MonsterImageView"]
  MonsterView["MonsterView"]
  SubareaView["SubareaView"]
  UpdateItemPricesUseCase["UpdateItemPricesUseCase"]
  end
  subgraph Domain
  PriceSource["PriceSource"]
  PriceSources["PriceSources"]
  end
  subgraph Infrastructure
  ItemDetailsLoader["ItemDetailsLoader"]
  ItemRows["ItemRows"]
  JavaHashMapOrder["JavaHashMapOrder"]
  PostgresItemPriceRepository["PostgresItemPriceRepository"]
  PostgresItemRepository["PostgresItemRepository"]
  end
  DofusItemsController --> GetItemPricesUseCase
  DofusItemsController --> GetItemsMetadataUseCase
  DofusItemsController --> UpdateItemPricesUseCase
  FarmZoneView --> AreaView
  FarmZoneView --> SubareaView
  GetItemPricesUseCase --> IItemPriceRepository
  GetItemsMetadataUseCase --> IItemRepository
  PostgresItemPriceRepository -.-> IItemPriceRepository
  PostgresItemRepository -.-> IItemRepository
  UpdateItemPricesUseCase --> IItemPriceRepository
  UpdateItemPricesUseCase --> PriceSources
```

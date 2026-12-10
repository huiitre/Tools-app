# Dofus / Items

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  DofusItemsController["DofusItemsController"]
  end
  subgraph Application
  GetItemsMetadataUseCase["GetItemsMetadataUseCase"]
  IItemRepository(["IItemRepository"])
  ItemImageView["ItemImageView"]
  ItemLightView["ItemLightView"]
  end
  subgraph Infrastructure
  PostgresItemRepository["PostgresItemRepository"]
  end
  DofusItemsController --> GetItemsMetadataUseCase
  GetItemsMetadataUseCase --> IItemRepository
  PostgresItemRepository -.-> IItemRepository
```

# Dofus / ItemTypes

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  DofusItemTypesController["DofusItemTypesController"]
  end
  subgraph Application
  IItemTypeRepository(["IItemTypeRepository"])
  ItemTypeView["ItemTypeView"]
  ListItemTypesUseCase["ListItemTypesUseCase"]
  end
  subgraph Infrastructure
  PostgresItemTypeRepository["PostgresItemTypeRepository"]
  end
  DofusItemTypesController --> ListItemTypesUseCase
  ListItemTypesUseCase --> IItemTypeRepository
  PostgresItemTypeRepository -.-> IItemTypeRepository
```

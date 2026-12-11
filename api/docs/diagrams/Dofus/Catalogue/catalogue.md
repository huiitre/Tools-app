# Dofus / Catalogue

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  DofusCatalogueController["DofusCatalogueController"]
  end
  subgraph Application
  CatalogueColumnView["CatalogueColumnView"]
  CatalogueColumns["CatalogueColumns"]
  CatalogueErrors["CatalogueErrors"]
  CatalogueSearchQuery["CatalogueSearchQuery"]
  CatalogueSearchView["CatalogueSearchView"]
  GetCatalogueColumnsUseCase["GetCatalogueColumnsUseCase"]
  GetCatalogueRecipeUseCase["GetCatalogueRecipeUseCase"]
  ICatalogueRepository(["ICatalogueRepository"])
  SearchCatalogueUseCase["SearchCatalogueUseCase"]
  end
  subgraph Infrastructure
  PostgresCatalogueRepository["PostgresCatalogueRepository"]
  end
  DofusCatalogueController --> GetCatalogueColumnsUseCase
  DofusCatalogueController --> GetCatalogueRecipeUseCase
  DofusCatalogueController --> SearchCatalogueUseCase
  GetCatalogueRecipeUseCase --> ICatalogueRepository
  PostgresCatalogueRepository -.-> ICatalogueRepository
  SearchCatalogueUseCase --> ICatalogueRepository
```

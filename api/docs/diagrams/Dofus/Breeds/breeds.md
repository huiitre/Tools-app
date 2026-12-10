# Dofus / Breeds

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  DofusBreedsController["DofusBreedsController"]
  end
  subgraph Application
  BreedView["BreedView"]
  IBreedRepository(["IBreedRepository"])
  ListBreedsUseCase["ListBreedsUseCase"]
  end
  subgraph Domain
  BreedSex["BreedSex"]
  BreedSexes["BreedSexes"]
  end
  subgraph Infrastructure
  PostgresBreedRepository["PostgresBreedRepository"]
  end
  DofusBreedsController --> ListBreedsUseCase
  ListBreedsUseCase --> IBreedRepository
  PostgresBreedRepository -.-> IBreedRepository
  PostgresBreedRepository --> BreedSexes
```

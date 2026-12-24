# EliteDangerous / FrenchNames

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  FrenchNameEntry["FrenchNameEntry"]
  FrenchNamesController["FrenchNamesController"]
  FrenchNamesRequest["FrenchNamesRequest"]
  FrenchNamesResponse["FrenchNamesResponse"]
  end
  subgraph Application
  IFrenchNameRepository(["IFrenchNameRepository"])
  LearnFrenchNamesUseCase["LearnFrenchNamesUseCase"]
  end
  subgraph Domain
  FrenchName["FrenchName"]
  end
  subgraph Infrastructure
  PostgresFrenchNameRepository["PostgresFrenchNameRepository"]
  end
  FrenchNamesController --> LearnFrenchNamesUseCase
  FrenchNamesController --> FrenchName
  IFrenchNameRepository --> FrenchName
  LearnFrenchNamesUseCase --> IFrenchNameRepository
  LearnFrenchNamesUseCase --> FrenchName
  PostgresFrenchNameRepository -.-> IFrenchNameRepository
  PostgresFrenchNameRepository --> FrenchName
```

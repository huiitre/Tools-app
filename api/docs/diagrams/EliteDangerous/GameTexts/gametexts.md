# EliteDangerous / GameTexts

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  GameTextEntry["GameTextEntry"]
  GameTextsController["GameTextsController"]
  GameTextsRequest["GameTextsRequest"]
  LearnedGameTextsResponse["LearnedGameTextsResponse"]
  end
  subgraph Application
  IGameTextRepository(["IGameTextRepository"])
  LearnGameTextsUseCase["LearnGameTextsUseCase"]
  ListGameTextsUseCase["ListGameTextsUseCase"]
  end
  subgraph Domain
  GameText["GameText"]
  end
  subgraph Infrastructure
  PostgresGameTextRepository["PostgresGameTextRepository"]
  end
  GameTextsController --> LearnGameTextsUseCase
  GameTextsController --> ListGameTextsUseCase
  GameTextsController --> GameText
  IGameTextRepository --> GameText
  LearnGameTextsUseCase --> IGameTextRepository
  LearnGameTextsUseCase --> GameText
  ListGameTextsUseCase --> IGameTextRepository
  ListGameTextsUseCase --> GameText
  PostgresGameTextRepository -.-> IGameTextRepository
  PostgresGameTextRepository --> GameText
```

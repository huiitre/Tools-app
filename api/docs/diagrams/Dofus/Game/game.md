# Dofus / Game

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  DofusGameController["DofusGameController"]
  end
  subgraph Application
  GameServerView["GameServerView"]
  GameVersionView["GameVersionView"]
  IGameRepository(["IGameRepository"])
  ListGameServersUseCase["ListGameServersUseCase"]
  ListGameVersionsUseCase["ListGameVersionsUseCase"]
  end
  subgraph Infrastructure
  PostgresGameRepository["PostgresGameRepository"]
  end
  DofusGameController --> ListGameServersUseCase
  DofusGameController --> ListGameVersionsUseCase
  ListGameServersUseCase --> IGameRepository
  ListGameVersionsUseCase --> IGameRepository
  PostgresGameRepository -.-> IGameRepository
```

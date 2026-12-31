# EliteDangerous / Powerplay

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  PowerplayController["PowerplayController"]
  end
  subgraph Application
  IPowerplaySearchRepository(["IPowerplaySearchRepository"])
  ISystemPowerplayRepository(["ISystemPowerplayRepository"])
  OriginCheckView["OriginCheckView"]
  PowerplayChanges["PowerplayChanges"]
  PowerplayCleaner["PowerplayCleaner"]
  PowerplayRecorder["PowerplayRecorder"]
  PowerplaySearchResultView["PowerplaySearchResultView"]
  PowerplaySystemView["PowerplaySystemView"]
  PowerplayTopic["PowerplayTopic"]
  SearchPowerplaySystemsUseCase["SearchPowerplaySystemsUseCase"]
  end
  subgraph Domain
  OriginCheck["OriginCheck"]
  OriginSystem["OriginSystem"]
  OriginVerdict["OriginVerdict"]
  PowerplayObjective["PowerplayObjective"]
  PowerplaySearch["PowerplaySearch"]
  SystemPowerplay["SystemPowerplay"]
  end
  subgraph Infrastructure
  EddnPowerplayHandler["EddnPowerplayHandler"]
  PostgresPowerplaySearchRepository["PostgresPowerplaySearchRepository"]
  PostgresSystemPowerplayRepository["PostgresSystemPowerplayRepository"]
  PowerplayBroadcastService["PowerplayBroadcastService"]
  PowerplayCleanupService["PowerplayCleanupService"]
  end
  EddnPowerplayHandler --> PowerplayChanges
  EddnPowerplayHandler --> PowerplayRecorder
  EddnPowerplayHandler --> SystemPowerplay
  IPowerplaySearchRepository --> OriginSystem
  IPowerplaySearchRepository --> PowerplaySearch
  IPowerplaySearchRepository --> SystemPowerplay
  ISystemPowerplayRepository --> SystemPowerplay
  OriginCheck --> OriginVerdict
  OriginCheckView --> OriginCheck
  OriginSystem --> SystemPowerplay
  PostgresPowerplaySearchRepository -.-> IPowerplaySearchRepository
  PostgresPowerplaySearchRepository --> OriginSystem
  PostgresPowerplaySearchRepository --> PowerplaySearch
  PostgresPowerplaySearchRepository --> SystemPowerplay
  PostgresSystemPowerplayRepository -.-> ISystemPowerplayRepository
  PostgresSystemPowerplayRepository --> SystemPowerplay
  PowerplayBroadcastService --> PowerplayChanges
  PowerplayChanges --> SystemPowerplay
  PowerplayCleaner --> ISystemPowerplayRepository
  PowerplayController --> SearchPowerplaySystemsUseCase
  PowerplayController --> PowerplaySearch
  PowerplayRecorder --> ISystemPowerplayRepository
  PowerplayRecorder --> SystemPowerplay
  PowerplaySearch --> PowerplayObjective
  PowerplaySearch --> OriginCheck
  PowerplaySearch --> OriginSystem
  PowerplaySearch --> SystemPowerplay
  PowerplaySearchResultView --> PowerplaySystemView
  PowerplaySearchResultView --> OriginCheck
  PowerplaySystemView --> OriginCheck
  PowerplaySystemView --> SystemPowerplay
  SearchPowerplaySystemsUseCase --> IPowerplaySearchRepository
  SearchPowerplaySystemsUseCase --> PowerplaySearch
  SearchPowerplaySystemsUseCase --> SystemPowerplay
```

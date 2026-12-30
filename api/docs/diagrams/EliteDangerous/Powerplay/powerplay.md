# EliteDangerous / Powerplay

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Application
  ISystemPowerplayRepository(["ISystemPowerplayRepository"])
  PowerplayCleaner["PowerplayCleaner"]
  PowerplayRecorder["PowerplayRecorder"]
  end
  subgraph Domain
  SystemPowerplay["SystemPowerplay"]
  end
  subgraph Infrastructure
  EddnPowerplayHandler["EddnPowerplayHandler"]
  PostgresSystemPowerplayRepository["PostgresSystemPowerplayRepository"]
  PowerplayCleanupService["PowerplayCleanupService"]
  end
  EddnPowerplayHandler --> PowerplayRecorder
  EddnPowerplayHandler --> SystemPowerplay
  ISystemPowerplayRepository --> SystemPowerplay
  PostgresSystemPowerplayRepository -.-> ISystemPowerplayRepository
  PostgresSystemPowerplayRepository --> SystemPowerplay
  PowerplayCleaner --> ISystemPowerplayRepository
  PowerplayRecorder --> ISystemPowerplayRepository
  PowerplayRecorder --> SystemPowerplay
```

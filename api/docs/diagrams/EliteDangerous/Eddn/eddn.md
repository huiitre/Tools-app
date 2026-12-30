# EliteDangerous / Eddn

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  EddnController["EddnController"]
  end
  subgraph Application
  EddnActivity["EddnActivity"]
  EddnOptions["EddnOptions"]
  EddnStatusView["EddnStatusView"]
  GetEddnStatusUseCase["GetEddnStatusUseCase"]
  end
  subgraph Domain
  EddnMessage["EddnMessage"]
  end
  subgraph Infrastructure
  EddnListenerService["EddnListenerService"]
  EddnMessageReader["EddnMessageReader"]
  end
  EddnActivity --> EddnMessage
  EddnController --> GetEddnStatusUseCase
  EddnListenerService --> EddnActivity
  EddnListenerService --> EddnOptions
  EddnMessageReader --> EddnMessage
  GetEddnStatusUseCase --> EddnActivity
  GetEddnStatusUseCase --> EddnOptions
```

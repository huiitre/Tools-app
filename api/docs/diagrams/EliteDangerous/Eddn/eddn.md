# EliteDangerous / Eddn

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  EddnController["EddnController"]
  end
  subgraph Application
  EddnActivity["EddnActivity"]
  EddnMessageDispatcher["EddnMessageDispatcher"]
  EddnOptions["EddnOptions"]
  EddnStatusView["EddnStatusView"]
  GetEddnStatusUseCase["GetEddnStatusUseCase"]
  IEddnMessageHandler(["IEddnMessageHandler"])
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
  EddnListenerService --> EddnMessageDispatcher
  EddnListenerService --> EddnOptions
  EddnMessageDispatcher --> EddnActivity
  EddnMessageDispatcher --> EddnMessage
  EddnMessageReader --> EddnMessage
  GetEddnStatusUseCase --> EddnActivity
  GetEddnStatusUseCase --> EddnOptions
  IEddnMessageHandler --> EddnMessage
```

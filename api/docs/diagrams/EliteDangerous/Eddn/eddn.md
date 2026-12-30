# EliteDangerous / Eddn

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  EddnController["EddnController"]
  end
  subgraph Application
  EddnActivity["EddnActivity"]
  EddnActivityView["EddnActivityView"]
  EddnMessageDispatcher["EddnMessageDispatcher"]
  EddnOptions["EddnOptions"]
  EddnStatusView["EddnStatusView"]
  EddnTopic["EddnTopic"]
  GetEddnActivityUseCase["GetEddnActivityUseCase"]
  GetEddnStatusUseCase["GetEddnStatusUseCase"]
  IEddnMessageHandler(["IEddnMessageHandler"])
  end
  subgraph Domain
  EddnMessage["EddnMessage"]
  end
  subgraph Infrastructure
  EddnActivityBroadcastService["EddnActivityBroadcastService"]
  EddnListenerService["EddnListenerService"]
  EddnMessageReader["EddnMessageReader"]
  end
  EddnActivity --> EddnMessage
  EddnActivityBroadcastService --> EddnActivity
  EddnActivityBroadcastService --> EddnOptions
  EddnController --> GetEddnActivityUseCase
  EddnController --> GetEddnStatusUseCase
  EddnListenerService --> EddnActivity
  EddnListenerService --> EddnMessageDispatcher
  EddnListenerService --> EddnOptions
  EddnMessageDispatcher --> EddnActivity
  EddnMessageDispatcher --> EddnMessage
  EddnMessageReader --> EddnMessage
  GetEddnActivityUseCase --> EddnActivity
  GetEddnActivityUseCase --> EddnOptions
  GetEddnStatusUseCase --> EddnActivity
  GetEddnStatusUseCase --> EddnOptions
  IEddnMessageHandler --> EddnMessage
```

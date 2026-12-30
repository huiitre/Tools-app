# Core / Realtime

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  InternalRealtimePublishController["InternalRealtimePublishController"]
  PublishRealtimeEventRequest["PublishRealtimeEventRequest"]
  end
  subgraph Application
  IRealtimePublisher(["IRealtimePublisher"])
  IRecipientResolver(["IRecipientResolver"])
  PublishRealtimeEventCommand["PublishRealtimeEventCommand"]
  PublishRealtimeEventUseCase["PublishRealtimeEventUseCase"]
  RealtimeEventService["RealtimeEventService"]
  RealtimeTopic["RealtimeTopic"]
  RealtimeTopicAccess["RealtimeTopicAccess"]
  end
  subgraph Infrastructure
  CoreHub["CoreHub"]
  PostgresRecipientResolver["PostgresRecipientResolver"]
  SignalRRealtimePublisher["SignalRRealtimePublisher"]
  end
  subgraph Autre
  RealtimeModule["RealtimeModule"]
  end
  CoreHub --> RealtimeTopicAccess
  InternalRealtimePublishController --> PublishRealtimeEventUseCase
  PostgresRecipientResolver -.-> IRecipientResolver
  PublishRealtimeEventUseCase --> RealtimeEventService
  RealtimeEventService --> IRealtimePublisher
  RealtimeEventService --> IRecipientResolver
  RealtimeTopicAccess --> RealtimeTopic
  SignalRRealtimePublisher -.-> IRealtimePublisher
```

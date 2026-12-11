# Dofus / Almanax

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  DofusAlmanaxController["DofusAlmanaxController"]
  end
  subgraph Application
  AddAlmanaxSubscriptionUseCase["AddAlmanaxSubscriptionUseCase"]
  AlmanaxSubscriptionNotifier["AlmanaxSubscriptionNotifier"]
  AlmanaxView["AlmanaxView"]
  GetAlmanaxCalendarUseCase["GetAlmanaxCalendarUseCase"]
  GetMyAlmanaxSubscriptionsUseCase["GetMyAlmanaxSubscriptionsUseCase"]
  IAlmanaxReader(["IAlmanaxReader"])
  IAlmanaxSubscriptionRepository(["IAlmanaxSubscriptionRepository"])
  RemoveAlmanaxSubscriptionUseCase["RemoveAlmanaxSubscriptionUseCase"]
  TriggerAlmanaxNotificationsUseCase["TriggerAlmanaxNotificationsUseCase"]
  end
  subgraph Domain
  AlmanaxCalendar["AlmanaxCalendar"]
  AlmanaxEntry["AlmanaxEntry"]
  end
  subgraph Infrastructure
  AlmanaxNotificationSchedulerService["AlmanaxNotificationSchedulerService"]
  PostgresAlmanaxReader["PostgresAlmanaxReader"]
  PostgresAlmanaxSubscriptionRepository["PostgresAlmanaxSubscriptionRepository"]
  end
  AddAlmanaxSubscriptionUseCase --> IAlmanaxReader
  AddAlmanaxSubscriptionUseCase --> IAlmanaxSubscriptionRepository
  AlmanaxCalendar --> AlmanaxEntry
  AlmanaxSubscriptionNotifier --> IAlmanaxReader
  AlmanaxSubscriptionNotifier --> IAlmanaxSubscriptionRepository
  AlmanaxSubscriptionNotifier --> AlmanaxCalendar
  DofusAlmanaxController --> AddAlmanaxSubscriptionUseCase
  DofusAlmanaxController --> GetAlmanaxCalendarUseCase
  DofusAlmanaxController --> GetMyAlmanaxSubscriptionsUseCase
  DofusAlmanaxController --> RemoveAlmanaxSubscriptionUseCase
  DofusAlmanaxController --> TriggerAlmanaxNotificationsUseCase
  GetAlmanaxCalendarUseCase --> IAlmanaxReader
  GetAlmanaxCalendarUseCase --> AlmanaxCalendar
  GetAlmanaxCalendarUseCase --> AlmanaxEntry
  GetMyAlmanaxSubscriptionsUseCase --> IAlmanaxSubscriptionRepository
  IAlmanaxReader --> AlmanaxEntry
  PostgresAlmanaxReader -.-> IAlmanaxReader
  PostgresAlmanaxReader --> AlmanaxCalendar
  PostgresAlmanaxReader --> AlmanaxEntry
  PostgresAlmanaxSubscriptionRepository -.-> IAlmanaxSubscriptionRepository
  RemoveAlmanaxSubscriptionUseCase --> IAlmanaxSubscriptionRepository
  TriggerAlmanaxNotificationsUseCase --> AlmanaxSubscriptionNotifier
```

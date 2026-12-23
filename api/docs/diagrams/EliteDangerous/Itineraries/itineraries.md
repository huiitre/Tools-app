# EliteDangerous / Itineraries

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  ImportItineraryRequest["ImportItineraryRequest"]
  ItinerariesController["ItinerariesController"]
  RenameItineraryRequest["RenameItineraryRequest"]
  UpdateProgressRequest["UpdateProgressRequest"]
  end
  subgraph Application
  DeleteItineraryUseCase["DeleteItineraryUseCase"]
  ExportItineraryUseCase["ExportItineraryUseCase"]
  GetItineraryUseCase["GetItineraryUseCase"]
  IItineraryRepository(["IItineraryRepository"])
  IRouteImporter(["IRouteImporter"])
  ImportItineraryCommand["ImportItineraryCommand"]
  ImportItineraryUseCase["ImportItineraryUseCase"]
  ImportedRoute["ImportedRoute"]
  ItineraryDetailView["ItineraryDetailView"]
  ItinerarySummaryView["ItinerarySummaryView"]
  ListItinerariesUseCase["ListItinerariesUseCase"]
  RenameItineraryCommand["RenameItineraryCommand"]
  RenameItineraryUseCase["RenameItineraryUseCase"]
  UpdateProgressCommand["UpdateProgressCommand"]
  UpdateProgressUseCase["UpdateProgressUseCase"]
  end
  subgraph Domain
  Itinerary["Itinerary"]
  ItineraryType["ItineraryType"]
  end
  subgraph Infrastructure
  PostgresItineraryRepository["PostgresItineraryRepository"]
  SpanshBodyRouteConverter["SpanshBodyRouteConverter"]
  SpanshEngineerRouteConverter["SpanshEngineerRouteConverter"]
  SpanshJson["SpanshJson"]
  SpanshJsonRouteImporter["SpanshJsonRouteImporter"]
  SpanshTouristRouteConverter["SpanshTouristRouteConverter"]
  SpanshTradeRouteConverter["SpanshTradeRouteConverter"]
  SpanshTravelRouteConverter["SpanshTravelRouteConverter"]
  end
  DeleteItineraryUseCase --> IItineraryRepository
  ExportItineraryUseCase --> IItineraryRepository
  GetItineraryUseCase --> IItineraryRepository
  IItineraryRepository --> Itinerary
  ImportItineraryUseCase --> IItineraryRepository
  ImportItineraryUseCase --> IRouteImporter
  ImportItineraryUseCase --> Itinerary
  ItinerariesController --> DeleteItineraryUseCase
  ItinerariesController --> ExportItineraryUseCase
  ItinerariesController --> GetItineraryUseCase
  ItinerariesController --> ImportItineraryUseCase
  ItinerariesController --> ListItinerariesUseCase
  ItinerariesController --> RenameItineraryUseCase
  ItinerariesController --> UpdateProgressUseCase
  Itinerary --> ItineraryType
  ListItinerariesUseCase --> IItineraryRepository
  PostgresItineraryRepository -.-> IItineraryRepository
  PostgresItineraryRepository --> Itinerary
  RenameItineraryUseCase --> IItineraryRepository
  SpanshBodyRouteConverter --> ItineraryType
  SpanshEngineerRouteConverter --> ItineraryType
  SpanshJsonRouteImporter -.-> IRouteImporter
  SpanshJsonRouteImporter --> ItineraryType
  SpanshTouristRouteConverter --> ItineraryType
  SpanshTradeRouteConverter --> ItineraryType
  SpanshTravelRouteConverter --> ItineraryType
  UpdateProgressUseCase --> IItineraryRepository
```

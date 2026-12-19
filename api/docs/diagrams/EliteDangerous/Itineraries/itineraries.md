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
  end
  subgraph Infrastructure
  PostgresItineraryRepository["PostgresItineraryRepository"]
  SpanshJsonRouteImporter["SpanshJsonRouteImporter"]
  SpanshTouristRouteConverter["SpanshTouristRouteConverter"]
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
  ListItinerariesUseCase --> IItineraryRepository
  PostgresItineraryRepository -.-> IItineraryRepository
  PostgresItineraryRepository --> Itinerary
  RenameItineraryUseCase --> IItineraryRepository
  SpanshJsonRouteImporter -.-> IRouteImporter
  UpdateProgressUseCase --> IItineraryRepository
```

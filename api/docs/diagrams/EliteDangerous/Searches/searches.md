# EliteDangerous / Searches

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  BodyItineraryRequest["BodyItineraryRequest"]
  BodySearchRequest["BodySearchRequest"]
  SavedSearchRequest["SavedSearchRequest"]
  SearchesController["SearchesController"]
  end
  subgraph Application
  CreateBodyItineraryUseCase["CreateBodyItineraryUseCase"]
  CreatedItinerary["CreatedItinerary"]
  DeleteSearchUseCase["DeleteSearchUseCase"]
  DeleteSystemSearchUseCase["DeleteSystemSearchUseCase"]
  IBodyRoutePlanner(["IBodyRoutePlanner"])
  IBodySearchSource(["IBodySearchSource"])
  ISavedSearchRepository(["ISavedSearchRepository"])
  ISystemNameSource(["ISystemNameSource"])
  ListSearchesUseCase["ListSearchesUseCase"]
  SaveSearchUseCase["SaveSearchUseCase"]
  SaveSystemSearchUseCase["SaveSystemSearchUseCase"]
  SavedSearchView["SavedSearchView"]
  SearchBodiesUseCase["SearchBodiesUseCase"]
  SuggestSystemNamesUseCase["SuggestSystemNamesUseCase"]
  UpdateSearchUseCase["UpdateSearchUseCase"]
  UpdateSystemSearchUseCase["UpdateSystemSearchUseCase"]
  end
  subgraph Domain
  BodyRoute["BodyRoute"]
  BodySearchCriteria["BodySearchCriteria"]
  BodySearchResult["BodySearchResult"]
  FoundBody["FoundBody"]
  FoundSystem["FoundSystem"]
  GalaxyPosition["GalaxyPosition"]
  RouteBody["RouteBody"]
  RouteSystem["RouteSystem"]
  SavedSearch["SavedSearch"]
  SearchType["SearchType"]
  ValueRange["ValueRange"]
  end
  subgraph Infrastructure
  PostgresSavedSearchRepository["PostgresSavedSearchRepository"]
  SpanshBodyRoutePlanner["SpanshBodyRoutePlanner"]
  SpanshBodySearchSource["SpanshBodySearchSource"]
  SpanshSystemNameSource["SpanshSystemNameSource"]
  end
  BodyItineraryRequest --> RouteSystem
  BodyRoute --> RouteSystem
  BodySearchCriteria --> ValueRange
  BodySearchRequest --> BodySearchCriteria
  BodySearchRequest --> GalaxyPosition
  BodySearchResult --> FoundSystem
  CreateBodyItineraryUseCase --> IBodyRoutePlanner
  CreateBodyItineraryUseCase --> BodyRoute
  DeleteSearchUseCase --> ISavedSearchRepository
  DeleteSystemSearchUseCase --> ISavedSearchRepository
  FoundSystem --> FoundBody
  IBodyRoutePlanner --> BodyRoute
  IBodySearchSource --> BodySearchCriteria
  IBodySearchSource --> BodySearchResult
  IBodySearchSource --> GalaxyPosition
  ISavedSearchRepository --> SavedSearch
  ListSearchesUseCase --> ISavedSearchRepository
  PostgresSavedSearchRepository -.-> ISavedSearchRepository
  PostgresSavedSearchRepository --> BodySearchCriteria
  PostgresSavedSearchRepository --> SavedSearch
  RouteSystem --> RouteBody
  SaveSearchUseCase --> ISavedSearchRepository
  SaveSearchUseCase --> BodySearchCriteria
  SaveSearchUseCase --> SavedSearch
  SaveSystemSearchUseCase --> ISavedSearchRepository
  SaveSystemSearchUseCase --> BodySearchCriteria
  SaveSystemSearchUseCase --> SavedSearch
  SavedSearch --> BodySearchCriteria
  SavedSearch --> SearchType
  SavedSearchRequest --> BodySearchCriteria
  SavedSearchView --> BodySearchCriteria
  SearchBodiesUseCase --> IBodySearchSource
  SearchBodiesUseCase --> BodySearchCriteria
  SearchBodiesUseCase --> BodySearchResult
  SearchBodiesUseCase --> GalaxyPosition
  SearchesController --> CreateBodyItineraryUseCase
  SearchesController --> DeleteSearchUseCase
  SearchesController --> DeleteSystemSearchUseCase
  SearchesController --> ListSearchesUseCase
  SearchesController --> SaveSearchUseCase
  SearchesController --> SaveSystemSearchUseCase
  SearchesController --> SearchBodiesUseCase
  SearchesController --> SuggestSystemNamesUseCase
  SearchesController --> UpdateSearchUseCase
  SearchesController --> UpdateSystemSearchUseCase
  SearchesController --> BodyRoute
  SearchesController --> BodySearchResult
  SpanshBodyRoutePlanner -.-> IBodyRoutePlanner
  SpanshBodyRoutePlanner --> BodyRoute
  SpanshBodyRoutePlanner --> RouteBody
  SpanshBodySearchSource -.-> IBodySearchSource
  SpanshBodySearchSource --> BodySearchCriteria
  SpanshBodySearchSource --> BodySearchResult
  SpanshBodySearchSource --> FoundBody
  SpanshBodySearchSource --> FoundSystem
  SpanshBodySearchSource --> GalaxyPosition
  SpanshBodySearchSource --> ValueRange
  SpanshSystemNameSource -.-> ISystemNameSource
  SuggestSystemNamesUseCase --> ISystemNameSource
  UpdateSearchUseCase --> ISavedSearchRepository
  UpdateSearchUseCase --> BodySearchCriteria
  UpdateSearchUseCase --> SavedSearch
  UpdateSystemSearchUseCase --> ISavedSearchRepository
  UpdateSystemSearchUseCase --> BodySearchCriteria
  UpdateSystemSearchUseCase --> SavedSearch
```

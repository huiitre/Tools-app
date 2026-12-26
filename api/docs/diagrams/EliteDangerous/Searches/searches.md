# EliteDangerous / Searches

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  BodyItineraryRequest["BodyItineraryRequest"]
  BodySearchRequest["BodySearchRequest"]
  SavedSearchRequest["SavedSearchRequest"]
  SearchesController["SearchesController"]
  TravelPlanRequest["TravelPlanRequest"]
  end
  subgraph Application
  CreateBodyItineraryUseCase["CreateBodyItineraryUseCase"]
  CreateTravelItineraryUseCase["CreateTravelItineraryUseCase"]
  CreatedItinerary["CreatedItinerary"]
  DeleteSearchUseCase["DeleteSearchUseCase"]
  DeleteSystemSearchUseCase["DeleteSystemSearchUseCase"]
  GetTravelPlanUseCase["GetTravelPlanUseCase"]
  IBodyRoutePlanner(["IBodyRoutePlanner"])
  IBodySearchSource(["IBodySearchSource"])
  ISavedSearchRepository(["ISavedSearchRepository"])
  ISystemNameSource(["ISystemNameSource"])
  ITravelRoutePlanner(["ITravelRoutePlanner"])
  ListSearchesUseCase["ListSearchesUseCase"]
  SaveSearchUseCase["SaveSearchUseCase"]
  SaveSystemSearchUseCase["SaveSystemSearchUseCase"]
  SavedSearchView["SavedSearchView"]
  SearchBodiesUseCase["SearchBodiesUseCase"]
  StartTravelPlanUseCase["StartTravelPlanUseCase"]
  StartedTravelPlan["StartedTravelPlan"]
  SuggestSystemNamesUseCase["SuggestSystemNamesUseCase"]
  TravelPlanView["TravelPlanView"]
  TravelProgress["TravelProgress"]
  TravelSummary["TravelSummary"]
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
  PlannedTravel["PlannedTravel"]
  RouteBody["RouteBody"]
  RouteSystem["RouteSystem"]
  SavedSearch["SavedSearch"]
  SearchType["SearchType"]
  TravelPlan["TravelPlan"]
  TravelRequest["TravelRequest"]
  ValueRange["ValueRange"]
  end
  subgraph Infrastructure
  PostgresSavedSearchRepository["PostgresSavedSearchRepository"]
  SpanshBodyRoutePlanner["SpanshBodyRoutePlanner"]
  SpanshBodySearchSource["SpanshBodySearchSource"]
  SpanshSystemNameSource["SpanshSystemNameSource"]
  SpanshTravelRoutePlanner["SpanshTravelRoutePlanner"]
  end
  BodyItineraryRequest --> RouteSystem
  BodyRoute --> RouteSystem
  BodySearchCriteria --> ValueRange
  BodySearchRequest --> BodySearchCriteria
  BodySearchRequest --> GalaxyPosition
  BodySearchResult --> FoundSystem
  CreateBodyItineraryUseCase --> IBodyRoutePlanner
  CreateBodyItineraryUseCase --> BodyRoute
  CreateTravelItineraryUseCase --> ITravelRoutePlanner
  DeleteSearchUseCase --> ISavedSearchRepository
  DeleteSystemSearchUseCase --> ISavedSearchRepository
  FoundSystem --> FoundBody
  GetTravelPlanUseCase --> ITravelRoutePlanner
  IBodyRoutePlanner --> BodyRoute
  IBodySearchSource --> BodySearchCriteria
  IBodySearchSource --> BodySearchResult
  IBodySearchSource --> GalaxyPosition
  ISavedSearchRepository --> SavedSearch
  ITravelRoutePlanner --> TravelPlan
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
  SearchesController --> CreateTravelItineraryUseCase
  SearchesController --> DeleteSearchUseCase
  SearchesController --> DeleteSystemSearchUseCase
  SearchesController --> GetTravelPlanUseCase
  SearchesController --> ListSearchesUseCase
  SearchesController --> SaveSearchUseCase
  SearchesController --> SaveSystemSearchUseCase
  SearchesController --> SearchBodiesUseCase
  SearchesController --> StartTravelPlanUseCase
  SearchesController --> SuggestSystemNamesUseCase
  SearchesController --> UpdateSearchUseCase
  SearchesController --> UpdateSystemSearchUseCase
  SearchesController --> BodyRoute
  SearchesController --> BodySearchResult
  SearchesController --> TravelRequest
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
  SpanshTravelRoutePlanner -.-> ITravelRoutePlanner
  SpanshTravelRoutePlanner --> PlannedTravel
  SpanshTravelRoutePlanner --> TravelPlan
  StartTravelPlanUseCase --> ITravelRoutePlanner
  StartTravelPlanUseCase --> TravelPlan
  StartTravelPlanUseCase --> TravelRequest
  SuggestSystemNamesUseCase --> ISystemNameSource
  TravelPlan --> BodyRoute
  TravelPlan --> TravelRequest
  TravelProgress --> PlannedTravel
  UpdateSearchUseCase --> ISavedSearchRepository
  UpdateSearchUseCase --> BodySearchCriteria
  UpdateSearchUseCase --> SavedSearch
  UpdateSystemSearchUseCase --> ISavedSearchRepository
  UpdateSystemSearchUseCase --> BodySearchCriteria
  UpdateSystemSearchUseCase --> SavedSearch
```

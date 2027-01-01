# EliteDangerous / Searches

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  BodyItineraryRequest["BodyItineraryRequest"]
  BodySearchRequest["BodySearchRequest"]
  SavedSearchRequest["SavedSearchRequest"]
  SearchesController["SearchesController"]
  SystemSearchRequest["SystemSearchRequest"]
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
  ISystemSearchSource(["ISystemSearchSource"])
  ITravelRoutePlanner(["ITravelRoutePlanner"])
  ListSearchesUseCase["ListSearchesUseCase"]
  SaveSearchUseCase["SaveSearchUseCase"]
  SaveSystemSearchUseCase["SaveSystemSearchUseCase"]
  SavedSearchView["SavedSearchView"]
  SearchBodiesUseCase["SearchBodiesUseCase"]
  SearchCriteriaJson["SearchCriteriaJson"]
  SearchSystemsUseCase["SearchSystemsUseCase"]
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
  CriteriaRules["CriteriaRules"]
  FoundBody["FoundBody"]
  FoundSystem["FoundSystem"]
  GalaxyPosition["GalaxyPosition"]
  ISearchCriteria(["ISearchCriteria"])
  MatchingSystem["MatchingSystem"]
  PlannedTravel["PlannedTravel"]
  RouteBody["RouteBody"]
  RouteSystem["RouteSystem"]
  SavedSearch["SavedSearch"]
  SearchType["SearchType"]
  SystemSearchCriteria["SystemSearchCriteria"]
  SystemSearchResult["SystemSearchResult"]
  TravelPlan["TravelPlan"]
  TravelRequest["TravelRequest"]
  ValueRange["ValueRange"]
  end
  subgraph Infrastructure
  PostgresSavedSearchRepository["PostgresSavedSearchRepository"]
  SpanshBodyRoutePlanner["SpanshBodyRoutePlanner"]
  SpanshBodySearchSource["SpanshBodySearchSource"]
  SpanshSearch["SpanshSearch"]
  SpanshSystemNameSource["SpanshSystemNameSource"]
  SpanshSystemSearchSource["SpanshSystemSearchSource"]
  SpanshTravelRoutePlanner["SpanshTravelRoutePlanner"]
  end
  BodyItineraryRequest --> RouteSystem
  BodyRoute --> RouteSystem
  BodySearchCriteria --> ValueRange
  BodySearchCriteria -.-> ISearchCriteria
  BodySearchCriteria --> CriteriaRules
  BodySearchCriteria --> SearchType
  BodySearchRequest --> BodySearchCriteria
  BodySearchRequest --> GalaxyPosition
  BodySearchResult --> FoundSystem
  CreateBodyItineraryUseCase --> IBodyRoutePlanner
  CreateBodyItineraryUseCase --> BodyRoute
  CreateTravelItineraryUseCase --> ITravelRoutePlanner
  CriteriaRules --> ValueRange
  DeleteSearchUseCase --> ISavedSearchRepository
  DeleteSystemSearchUseCase --> ISavedSearchRepository
  FoundSystem --> FoundBody
  GetTravelPlanUseCase --> ITravelRoutePlanner
  IBodyRoutePlanner --> BodyRoute
  IBodySearchSource --> BodySearchCriteria
  IBodySearchSource --> BodySearchResult
  IBodySearchSource --> GalaxyPosition
  ISavedSearchRepository --> ISearchCriteria
  ISavedSearchRepository --> SavedSearch
  ISavedSearchRepository --> SearchType
  ISearchCriteria --> SearchType
  ISystemSearchSource --> GalaxyPosition
  ISystemSearchSource --> SystemSearchCriteria
  ISystemSearchSource --> SystemSearchResult
  ITravelRoutePlanner --> TravelPlan
  ListSearchesUseCase --> ISavedSearchRepository
  PostgresSavedSearchRepository -.-> ISavedSearchRepository
  PostgresSavedSearchRepository --> SavedSearch
  RouteSystem --> RouteBody
  SaveSearchUseCase --> ISavedSearchRepository
  SaveSearchUseCase --> ISearchCriteria
  SaveSearchUseCase --> SavedSearch
  SaveSystemSearchUseCase --> ISavedSearchRepository
  SaveSystemSearchUseCase --> ISearchCriteria
  SaveSystemSearchUseCase --> SavedSearch
  SavedSearch --> ISearchCriteria
  SavedSearchRequest --> ISearchCriteria
  SavedSearchRequest --> SearchType
  SearchBodiesUseCase --> IBodySearchSource
  SearchBodiesUseCase --> BodySearchCriteria
  SearchBodiesUseCase --> BodySearchResult
  SearchBodiesUseCase --> GalaxyPosition
  SearchCriteriaJson --> BodySearchCriteria
  SearchCriteriaJson --> CriteriaRules
  SearchCriteriaJson --> ISearchCriteria
  SearchCriteriaJson --> SearchType
  SearchCriteriaJson --> SystemSearchCriteria
  SearchSystemsUseCase --> ISystemSearchSource
  SearchSystemsUseCase --> GalaxyPosition
  SearchSystemsUseCase --> SystemSearchCriteria
  SearchSystemsUseCase --> SystemSearchResult
  SearchesController --> CreateBodyItineraryUseCase
  SearchesController --> CreateTravelItineraryUseCase
  SearchesController --> DeleteSearchUseCase
  SearchesController --> DeleteSystemSearchUseCase
  SearchesController --> GetTravelPlanUseCase
  SearchesController --> ListSearchesUseCase
  SearchesController --> SaveSearchUseCase
  SearchesController --> SaveSystemSearchUseCase
  SearchesController --> SearchBodiesUseCase
  SearchesController --> SearchSystemsUseCase
  SearchesController --> StartTravelPlanUseCase
  SearchesController --> SuggestSystemNamesUseCase
  SearchesController --> UpdateSearchUseCase
  SearchesController --> UpdateSystemSearchUseCase
  SearchesController --> BodyRoute
  SearchesController --> BodySearchResult
  SearchesController --> SearchType
  SearchesController --> SystemSearchResult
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
  SpanshSearch --> GalaxyPosition
  SpanshSearch --> ValueRange
  SpanshSystemNameSource -.-> ISystemNameSource
  SpanshSystemSearchSource -.-> ISystemSearchSource
  SpanshSystemSearchSource --> GalaxyPosition
  SpanshSystemSearchSource --> MatchingSystem
  SpanshSystemSearchSource --> SystemSearchCriteria
  SpanshSystemSearchSource --> SystemSearchResult
  SpanshTravelRoutePlanner -.-> ITravelRoutePlanner
  SpanshTravelRoutePlanner --> PlannedTravel
  SpanshTravelRoutePlanner --> TravelPlan
  StartTravelPlanUseCase --> ITravelRoutePlanner
  StartTravelPlanUseCase --> TravelPlan
  StartTravelPlanUseCase --> TravelRequest
  SuggestSystemNamesUseCase --> ISystemNameSource
  SystemSearchCriteria --> ValueRange
  SystemSearchCriteria -.-> ISearchCriteria
  SystemSearchCriteria --> CriteriaRules
  SystemSearchCriteria --> SearchType
  SystemSearchRequest --> SystemSearchCriteria
  SystemSearchRequest --> GalaxyPosition
  SystemSearchResult --> MatchingSystem
  TravelPlan --> BodyRoute
  TravelPlan --> TravelRequest
  TravelProgress --> PlannedTravel
  UpdateSearchUseCase --> ISavedSearchRepository
  UpdateSearchUseCase --> ISearchCriteria
  UpdateSearchUseCase --> SavedSearch
  UpdateSystemSearchUseCase --> ISavedSearchRepository
  UpdateSystemSearchUseCase --> ISearchCriteria
  UpdateSystemSearchUseCase --> SavedSearch
```

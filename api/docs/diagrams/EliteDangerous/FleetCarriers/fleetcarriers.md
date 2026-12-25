# EliteDangerous / FleetCarriers

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  CarrierFuelRequest["CarrierFuelRequest"]
  CarrierRoutePlanRequest["CarrierRoutePlanRequest"]
  FleetCarrierStateRequest["FleetCarrierStateRequest"]
  FleetCarriersController["FleetCarriersController"]
  PlannedCarrierRouteRequest["PlannedCarrierRouteRequest"]
  end
  subgraph Application
  AbandonCarrierRouteUseCase["AbandonCarrierRouteUseCase"]
  CarrierBalanceNotifier["CarrierBalanceNotifier"]
  CarrierRangeView["CarrierRangeView"]
  CarrierRouteFollower["CarrierRouteFollower"]
  CarrierRouteStepView["CarrierRouteStepView"]
  CarrierRouteView["CarrierRouteView"]
  FleetCarrierSettingsReader["FleetCarrierSettingsReader"]
  FleetCarrierSettingsView["FleetCarrierSettingsView"]
  FleetCarrierView["FleetCarrierView"]
  FollowPlannedCarrierRouteUseCase["FollowPlannedCarrierRouteUseCase"]
  GetFleetCarrierSettingsUseCase["GetFleetCarrierSettingsUseCase"]
  ICarrierRoutePlanner(["ICarrierRoutePlanner"])
  ICarrierRouteReader(["ICarrierRouteReader"])
  IFleetCarrierRepository(["IFleetCarrierRepository"])
  ISystemPositionSource(["ISystemPositionSource"])
  ImportCarrierRouteUseCase["ImportCarrierRouteUseCase"]
  ListFleetCarriersUseCase["ListFleetCarriersUseCase"]
  OwnedFleetCarrier["OwnedFleetCarrier"]
  PlanCarrierRouteUseCase["PlanCarrierRouteUseCase"]
  RecordFleetCarrierUseCase["RecordFleetCarrierUseCase"]
  SystemCoordinates["SystemCoordinates"]
  UpdateFleetCarrierSettingsUseCase["UpdateFleetCarrierSettingsUseCase"]
  end
  subgraph Domain
  BalanceProjection["BalanceProjection"]
  CarrierFinance["CarrierFinance"]
  CarrierFuel["CarrierFuel"]
  CarrierJump["CarrierJump"]
  CarrierObservation["CarrierObservation"]
  CarrierPosition["CarrierPosition"]
  CarrierRange["CarrierRange"]
  CarrierRoute["CarrierRoute"]
  CarrierRoutePlan["CarrierRoutePlan"]
  CarrierRouteStep["CarrierRouteStep"]
  CarrierService["CarrierService"]
  CarrierShip["CarrierShip"]
  CarrierShips["CarrierShips"]
  CarrierStatus["CarrierStatus"]
  CarrierUpkeep["CarrierUpkeep"]
  FleetCarrier["FleetCarrier"]
  PlannedCarrierRoute["PlannedCarrierRoute"]
  ServiceUpkeep["ServiceUpkeep"]
  TritiumAtStep["TritiumAtStep"]
  TritiumConsumption["TritiumConsumption"]
  TritiumProjection["TritiumProjection"]
  UpkeepDuration["UpkeepDuration"]
  end
  subgraph Infrastructure
  CarrierBalanceSchedulerService["CarrierBalanceSchedulerService"]
  PostgresFleetCarrierRepository["PostgresFleetCarrierRepository"]
  SpanshCarrierRoutePlanner["SpanshCarrierRoutePlanner"]
  SpanshCarrierRouteReader["SpanshCarrierRouteReader"]
  SpanshSystemPositionSource["SpanshSystemPositionSource"]
  end
  AbandonCarrierRouteUseCase --> IFleetCarrierRepository
  BalanceProjection --> CarrierFinance
  BalanceProjection --> UpkeepDuration
  CarrierBalanceNotifier --> FleetCarrierSettingsReader
  CarrierBalanceNotifier --> IFleetCarrierRepository
  CarrierBalanceNotifier --> BalanceProjection
  CarrierObservation --> CarrierFinance
  CarrierObservation --> CarrierFuel
  CarrierObservation --> CarrierJump
  CarrierObservation --> CarrierPosition
  CarrierObservation --> CarrierShips
  CarrierObservation --> CarrierStatus
  CarrierRange --> TritiumConsumption
  CarrierRangeView --> CarrierRange
  CarrierRangeView --> CarrierFuel
  CarrierRangeView --> CarrierStatus
  CarrierRoute --> CarrierRouteStep
  CarrierRouteFollower --> FleetCarrierSettingsReader
  CarrierRouteFollower --> IFleetCarrierRepository
  CarrierRouteFollower --> CarrierRoute
  CarrierRouteFollower --> CarrierRouteStep
  CarrierRouteFollower --> FleetCarrier
  CarrierRoutePlan --> FleetCarrier
  CarrierRoutePlanRequest --> CarrierRoutePlan
  CarrierRouteStepView --> CarrierRouteStep
  CarrierRouteStepView --> TritiumAtStep
  CarrierRouteView --> CarrierFuel
  CarrierRouteView --> CarrierRoute
  CarrierRouteView --> CarrierStatus
  CarrierRouteView --> TritiumProjection
  CarrierShips --> CarrierShip
  CarrierStatus --> CarrierService
  CarrierUpkeep --> CarrierFuel
  CarrierUpkeep --> CarrierService
  CarrierUpkeep --> ServiceUpkeep
  FleetCarrier --> CarrierFinance
  FleetCarrier --> CarrierFuel
  FleetCarrier --> CarrierJump
  FleetCarrier --> CarrierObservation
  FleetCarrier --> CarrierPosition
  FleetCarrier --> CarrierRoute
  FleetCarrier --> CarrierShips
  FleetCarrier --> CarrierStatus
  FleetCarrier --> TritiumConsumption
  FleetCarrierStateRequest --> CarrierFinance
  FleetCarrierStateRequest --> CarrierFuel
  FleetCarrierStateRequest --> CarrierJump
  FleetCarrierStateRequest --> CarrierObservation
  FleetCarrierStateRequest --> CarrierPosition
  FleetCarrierStateRequest --> CarrierShips
  FleetCarrierStateRequest --> CarrierStatus
  FleetCarrierView --> BalanceProjection
  FleetCarrierView --> CarrierFinance
  FleetCarrierView --> CarrierFuel
  FleetCarrierView --> CarrierJump
  FleetCarrierView --> CarrierPosition
  FleetCarrierView --> CarrierShips
  FleetCarrierView --> CarrierStatus
  FleetCarrierView --> CarrierUpkeep
  FleetCarrierView --> FleetCarrier
  FleetCarrierView --> ServiceUpkeep
  FleetCarriersController --> AbandonCarrierRouteUseCase
  FleetCarriersController --> FollowPlannedCarrierRouteUseCase
  FleetCarriersController --> GetFleetCarrierSettingsUseCase
  FleetCarriersController --> ImportCarrierRouteUseCase
  FleetCarriersController --> ListFleetCarriersUseCase
  FleetCarriersController --> PlanCarrierRouteUseCase
  FleetCarriersController --> RecordFleetCarrierUseCase
  FleetCarriersController --> UpdateFleetCarrierSettingsUseCase
  FleetCarriersController --> PlannedCarrierRoute
  FollowPlannedCarrierRouteUseCase --> CarrierRouteFollower
  FollowPlannedCarrierRouteUseCase --> CarrierRouteStep
  GetFleetCarrierSettingsUseCase --> FleetCarrierSettingsReader
  ICarrierRoutePlanner --> CarrierRoutePlan
  ICarrierRoutePlanner --> PlannedCarrierRoute
  ICarrierRouteReader --> CarrierRouteStep
  IFleetCarrierRepository --> FleetCarrier
  ImportCarrierRouteUseCase --> CarrierRouteFollower
  ImportCarrierRouteUseCase --> ICarrierRouteReader
  ListFleetCarriersUseCase --> FleetCarrierSettingsReader
  ListFleetCarriersUseCase --> IFleetCarrierRepository
  OwnedFleetCarrier --> FleetCarrier
  PlanCarrierRouteUseCase --> ICarrierRoutePlanner
  PlanCarrierRouteUseCase --> IFleetCarrierRepository
  PlanCarrierRouteUseCase --> CarrierRoutePlan
  PlanCarrierRouteUseCase --> PlannedCarrierRoute
  PlannedCarrierRoute --> CarrierRouteStep
  PlannedCarrierRouteRequest --> CarrierRouteStep
  PostgresFleetCarrierRepository -.-> IFleetCarrierRepository
  PostgresFleetCarrierRepository --> CarrierFinance
  PostgresFleetCarrierRepository --> CarrierFuel
  PostgresFleetCarrierRepository --> CarrierJump
  PostgresFleetCarrierRepository --> CarrierPosition
  PostgresFleetCarrierRepository --> CarrierRoute
  PostgresFleetCarrierRepository --> CarrierShips
  PostgresFleetCarrierRepository --> CarrierStatus
  PostgresFleetCarrierRepository --> FleetCarrier
  RecordFleetCarrierUseCase --> FleetCarrierSettingsReader
  RecordFleetCarrierUseCase --> IFleetCarrierRepository
  RecordFleetCarrierUseCase --> ISystemPositionSource
  RecordFleetCarrierUseCase --> CarrierObservation
  RecordFleetCarrierUseCase --> CarrierPosition
  RecordFleetCarrierUseCase --> FleetCarrier
  SpanshCarrierRoutePlanner -.-> ICarrierRoutePlanner
  SpanshCarrierRoutePlanner --> CarrierRoutePlan
  SpanshCarrierRoutePlanner --> PlannedCarrierRoute
  SpanshCarrierRoutePlanner --> TritiumConsumption
  SpanshCarrierRouteReader -.-> ICarrierRouteReader
  SpanshCarrierRouteReader --> CarrierRouteStep
  SpanshSystemPositionSource -.-> ISystemPositionSource
  TritiumProjection --> CarrierRoute
  TritiumProjection --> TritiumAtStep
  TritiumProjection --> TritiumConsumption
```

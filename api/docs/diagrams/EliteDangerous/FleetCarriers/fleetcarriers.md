# EliteDangerous / FleetCarriers

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  CarrierFuelRequest["CarrierFuelRequest"]
  FleetCarrierStateRequest["FleetCarrierStateRequest"]
  FleetCarriersController["FleetCarriersController"]
  end
  subgraph Application
  AbandonCarrierRouteUseCase["AbandonCarrierRouteUseCase"]
  CarrierBalanceNotifier["CarrierBalanceNotifier"]
  CarrierRangeView["CarrierRangeView"]
  CarrierRouteStepView["CarrierRouteStepView"]
  CarrierRouteView["CarrierRouteView"]
  FleetCarrierSettingsReader["FleetCarrierSettingsReader"]
  FleetCarrierSettingsView["FleetCarrierSettingsView"]
  FleetCarrierView["FleetCarrierView"]
  GetFleetCarrierSettingsUseCase["GetFleetCarrierSettingsUseCase"]
  ICarrierRouteReader(["ICarrierRouteReader"])
  IFleetCarrierRepository(["IFleetCarrierRepository"])
  ISystemPositionSource(["ISystemPositionSource"])
  ImportCarrierRouteUseCase["ImportCarrierRouteUseCase"]
  ListFleetCarriersUseCase["ListFleetCarriersUseCase"]
  OwnedFleetCarrier["OwnedFleetCarrier"]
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
  CarrierRouteStep["CarrierRouteStep"]
  CarrierService["CarrierService"]
  CarrierShip["CarrierShip"]
  CarrierShips["CarrierShips"]
  CarrierStatus["CarrierStatus"]
  CarrierUpkeep["CarrierUpkeep"]
  FleetCarrier["FleetCarrier"]
  ServiceUpkeep["ServiceUpkeep"]
  TritiumAtStep["TritiumAtStep"]
  TritiumConsumption["TritiumConsumption"]
  TritiumProjection["TritiumProjection"]
  UpkeepDuration["UpkeepDuration"]
  end
  subgraph Infrastructure
  CarrierBalanceSchedulerService["CarrierBalanceSchedulerService"]
  PostgresFleetCarrierRepository["PostgresFleetCarrierRepository"]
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
  FleetCarriersController --> GetFleetCarrierSettingsUseCase
  FleetCarriersController --> ImportCarrierRouteUseCase
  FleetCarriersController --> ListFleetCarriersUseCase
  FleetCarriersController --> RecordFleetCarrierUseCase
  FleetCarriersController --> UpdateFleetCarrierSettingsUseCase
  GetFleetCarrierSettingsUseCase --> FleetCarrierSettingsReader
  ICarrierRouteReader --> CarrierRouteStep
  IFleetCarrierRepository --> FleetCarrier
  ImportCarrierRouteUseCase --> FleetCarrierSettingsReader
  ImportCarrierRouteUseCase --> ICarrierRouteReader
  ImportCarrierRouteUseCase --> IFleetCarrierRepository
  ImportCarrierRouteUseCase --> CarrierRoute
  ImportCarrierRouteUseCase --> CarrierRouteStep
  ImportCarrierRouteUseCase --> FleetCarrier
  ListFleetCarriersUseCase --> FleetCarrierSettingsReader
  ListFleetCarriersUseCase --> IFleetCarrierRepository
  OwnedFleetCarrier --> FleetCarrier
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
  SpanshCarrierRouteReader -.-> ICarrierRouteReader
  SpanshCarrierRouteReader --> CarrierRouteStep
  SpanshSystemPositionSource -.-> ISystemPositionSource
  TritiumProjection --> CarrierRoute
  TritiumProjection --> TritiumAtStep
  TritiumProjection --> TritiumConsumption
```

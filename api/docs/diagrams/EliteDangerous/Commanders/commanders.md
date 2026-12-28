# EliteDangerous / Commanders

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  CommanderStateRequest["CommanderStateRequest"]
  CommandersController["CommandersController"]
  end
  subgraph Application
  ICommanderStateRepository(["ICommanderStateRepository"])
  ListCommanderStatesUseCase["ListCommanderStatesUseCase"]
  RecordCommanderStateUseCase["RecordCommanderStateUseCase"]
  end
  subgraph Domain
  CargoStock["CargoStock"]
  CommanderObservation["CommanderObservation"]
  CommanderShip["CommanderShip"]
  CommanderState["CommanderState"]
  EngineerProgress["EngineerProgress"]
  EngineerStanding["EngineerStanding"]
  EngineerStandings["EngineerStandings"]
  MaterialStock["MaterialStock"]
  ModuleEngineering["ModuleEngineering"]
  ModuleModifier["ModuleModifier"]
  ShipLockerStock["ShipLockerStock"]
  ShipModule["ShipModule"]
  SoldShip["SoldShip"]
  StockLine["StockLine"]
  end
  subgraph Infrastructure
  PostgresCommanderStateRepository["PostgresCommanderStateRepository"]
  end
  CargoStock --> StockLine
  CommanderObservation --> CargoStock
  CommanderObservation --> CommanderShip
  CommanderObservation --> EngineerStandings
  CommanderObservation --> MaterialStock
  CommanderObservation --> ShipLockerStock
  CommanderObservation --> SoldShip
  CommanderShip --> ShipModule
  CommanderState --> CargoStock
  CommanderState --> CommanderObservation
  CommanderState --> CommanderShip
  CommanderState --> EngineerStandings
  CommanderState --> MaterialStock
  CommanderState --> ShipLockerStock
  CommanderState --> StockLine
  CommanderStateRequest --> CargoStock
  CommanderStateRequest --> CommanderObservation
  CommanderStateRequest --> CommanderShip
  CommanderStateRequest --> EngineerStandings
  CommanderStateRequest --> MaterialStock
  CommanderStateRequest --> ShipLockerStock
  CommanderStateRequest --> SoldShip
  CommandersController --> ListCommanderStatesUseCase
  CommandersController --> RecordCommanderStateUseCase
  CommandersController --> CommanderState
  EngineerStandings --> EngineerStanding
  ICommanderStateRepository --> CommanderState
  ListCommanderStatesUseCase --> ICommanderStateRepository
  ListCommanderStatesUseCase --> CommanderState
  MaterialStock --> StockLine
  ModuleEngineering --> ModuleModifier
  PostgresCommanderStateRepository -.-> ICommanderStateRepository
  PostgresCommanderStateRepository --> CargoStock
  PostgresCommanderStateRepository --> CommanderShip
  PostgresCommanderStateRepository --> CommanderState
  PostgresCommanderStateRepository --> EngineerStandings
  PostgresCommanderStateRepository --> MaterialStock
  PostgresCommanderStateRepository --> ShipLockerStock
  PostgresCommanderStateRepository --> ShipModule
  RecordCommanderStateUseCase --> ICommanderStateRepository
  RecordCommanderStateUseCase --> CommanderObservation
  RecordCommanderStateUseCase --> CommanderState
  ShipLockerStock --> StockLine
  ShipModule --> ModuleEngineering
```

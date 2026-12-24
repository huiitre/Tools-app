# EliteDangerous / Engineering

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  EngineeringController["EngineeringController"]
  EngineeringStateRequest["EngineeringStateRequest"]
  WishlistChangeRequest["WishlistChangeRequest"]
  WishlistLineRequest["WishlistLineRequest"]
  end
  subgraph Application
  AddWishlistLineUseCase["AddWishlistLineUseCase"]
  ICommanderEngineeringRepository(["ICommanderEngineeringRepository"])
  IEngineeringCatalogue(["IEngineeringCatalogue"])
  IEngineeringWishlistRepository(["IEngineeringWishlistRepository"])
  ListEngineeringFleetUseCase["ListEngineeringFleetUseCase"]
  ListEngineeringStatesUseCase["ListEngineeringStatesUseCase"]
  ListShipBlueprintsUseCase["ListShipBlueprintsUseCase"]
  ListShoppingListsUseCase["ListShoppingListsUseCase"]
  ListWishlistUseCase["ListWishlistUseCase"]
  RecordEngineeringStateUseCase["RecordEngineeringStateUseCase"]
  RemoveWishlistLineUseCase["RemoveWishlistLineUseCase"]
  UpdateWishlistLineUseCase["UpdateWishlistLineUseCase"]
  end
  subgraph Domain
  Blueprint["Blueprint"]
  BlueprintEffect["BlueprintEffect"]
  BlueprintGrade["BlueprintGrade"]
  BlueprintIngredient["BlueprintIngredient"]
  CargoStock["CargoStock"]
  CommanderEngineering["CommanderEngineering"]
  CommanderShip["CommanderShip"]
  EngineerStanding["EngineerStanding"]
  EngineerStandings["EngineerStandings"]
  EngineeringFleet["EngineeringFleet"]
  EngineeringObservation["EngineeringObservation"]
  EngineeringTargets["EngineeringTargets"]
  FleetModule["FleetModule"]
  FleetShip["FleetShip"]
  LineEngineer["LineEngineer"]
  MaterialStock["MaterialStock"]
  MaterialTrade["MaterialTrade"]
  MaterialTrader["MaterialTrader"]
  ModuleEngineering["ModuleEngineering"]
  ModuleInfo["ModuleInfo"]
  ModuleModifier["ModuleModifier"]
  NewWishlistLine["NewWishlistLine"]
  ShipLockerStock["ShipLockerStock"]
  ShipModule["ShipModule"]
  ShoppingLine["ShoppingLine"]
  ShoppingList["ShoppingList"]
  ShoppingMaterial["ShoppingMaterial"]
  SoldShip["SoldShip"]
  StockLine["StockLine"]
  TradeSide["TradeSide"]
  TraderMaterial["TraderMaterial"]
  WishlistLine["WishlistLine"]
  end
  subgraph Infrastructure
  PostgresCommanderEngineeringRepository["PostgresCommanderEngineeringRepository"]
  PostgresEngineeringCatalogue["PostgresEngineeringCatalogue"]
  PostgresEngineeringWishlistRepository["PostgresEngineeringWishlistRepository"]
  end
  AddWishlistLineUseCase --> IEngineeringCatalogue
  AddWishlistLineUseCase --> IEngineeringWishlistRepository
  AddWishlistLineUseCase --> NewWishlistLine
  AddWishlistLineUseCase --> WishlistLine
  Blueprint --> BlueprintGrade
  BlueprintGrade --> BlueprintEffect
  BlueprintGrade --> BlueprintIngredient
  CargoStock --> StockLine
  CommanderEngineering --> CargoStock
  CommanderEngineering --> CommanderShip
  CommanderEngineering --> EngineerStandings
  CommanderEngineering --> EngineeringObservation
  CommanderEngineering --> MaterialStock
  CommanderEngineering --> ShipLockerStock
  CommanderShip --> ShipModule
  EngineerStandings --> EngineerStanding
  EngineeringController --> AddWishlistLineUseCase
  EngineeringController --> ListEngineeringFleetUseCase
  EngineeringController --> ListEngineeringStatesUseCase
  EngineeringController --> ListShipBlueprintsUseCase
  EngineeringController --> ListShoppingListsUseCase
  EngineeringController --> ListWishlistUseCase
  EngineeringController --> RecordEngineeringStateUseCase
  EngineeringController --> RemoveWishlistLineUseCase
  EngineeringController --> UpdateWishlistLineUseCase
  EngineeringController --> Blueprint
  EngineeringController --> CommanderEngineering
  EngineeringController --> EngineeringFleet
  EngineeringController --> ShoppingList
  EngineeringController --> WishlistLine
  EngineeringFleet --> Blueprint
  EngineeringFleet --> CommanderEngineering
  EngineeringFleet --> EngineerStandings
  EngineeringFleet --> EngineeringTargets
  EngineeringFleet --> FleetModule
  EngineeringFleet --> FleetShip
  EngineeringFleet --> ModuleInfo
  EngineeringFleet --> ShipModule
  EngineeringObservation --> CargoStock
  EngineeringObservation --> CommanderShip
  EngineeringObservation --> EngineerStandings
  EngineeringObservation --> MaterialStock
  EngineeringObservation --> ShipLockerStock
  EngineeringObservation --> SoldShip
  EngineeringStateRequest --> CargoStock
  EngineeringStateRequest --> CommanderShip
  EngineeringStateRequest --> EngineerStandings
  EngineeringStateRequest --> EngineeringObservation
  EngineeringStateRequest --> MaterialStock
  EngineeringStateRequest --> ShipLockerStock
  EngineeringStateRequest --> SoldShip
  FleetModule --> Blueprint
  FleetModule --> ModuleEngineering
  FleetShip --> Blueprint
  FleetShip --> FleetModule
  ICommanderEngineeringRepository --> CommanderEngineering
  IEngineeringCatalogue --> Blueprint
  IEngineeringCatalogue --> ModuleInfo
  IEngineeringCatalogue --> TraderMaterial
  IEngineeringWishlistRepository --> NewWishlistLine
  IEngineeringWishlistRepository --> WishlistLine
  LineEngineer --> EngineerStanding
  ListEngineeringFleetUseCase --> ICommanderEngineeringRepository
  ListEngineeringFleetUseCase --> IEngineeringCatalogue
  ListEngineeringFleetUseCase --> EngineeringFleet
  ListEngineeringStatesUseCase --> ICommanderEngineeringRepository
  ListEngineeringStatesUseCase --> CommanderEngineering
  ListShipBlueprintsUseCase --> IEngineeringCatalogue
  ListShipBlueprintsUseCase --> Blueprint
  ListShoppingListsUseCase --> ICommanderEngineeringRepository
  ListShoppingListsUseCase --> IEngineeringCatalogue
  ListShoppingListsUseCase --> IEngineeringWishlistRepository
  ListShoppingListsUseCase --> ShoppingList
  ListWishlistUseCase --> IEngineeringWishlistRepository
  ListWishlistUseCase --> WishlistLine
  MaterialStock --> StockLine
  MaterialTrade --> TradeSide
  MaterialTrader --> TraderMaterial
  MaterialTrader --> MaterialTrade
  MaterialTrader --> TradeSide
  ModuleEngineering --> ModuleModifier
  NewWishlistLine --> Blueprint
  NewWishlistLine --> EngineeringTargets
  PostgresCommanderEngineeringRepository -.-> ICommanderEngineeringRepository
  PostgresCommanderEngineeringRepository --> CargoStock
  PostgresCommanderEngineeringRepository --> CommanderEngineering
  PostgresCommanderEngineeringRepository --> CommanderShip
  PostgresCommanderEngineeringRepository --> EngineerStandings
  PostgresCommanderEngineeringRepository --> MaterialStock
  PostgresCommanderEngineeringRepository --> ShipLockerStock
  PostgresCommanderEngineeringRepository --> ShipModule
  PostgresEngineeringCatalogue -.-> IEngineeringCatalogue
  PostgresEngineeringCatalogue --> Blueprint
  PostgresEngineeringCatalogue --> BlueprintEffect
  PostgresEngineeringCatalogue --> BlueprintGrade
  PostgresEngineeringCatalogue --> BlueprintIngredient
  PostgresEngineeringCatalogue --> ModuleInfo
  PostgresEngineeringCatalogue --> TraderMaterial
  PostgresEngineeringWishlistRepository -.-> IEngineeringWishlistRepository
  PostgresEngineeringWishlistRepository --> Blueprint
  PostgresEngineeringWishlistRepository --> NewWishlistLine
  PostgresEngineeringWishlistRepository --> WishlistLine
  RecordEngineeringStateUseCase --> ICommanderEngineeringRepository
  RecordEngineeringStateUseCase --> CommanderEngineering
  RecordEngineeringStateUseCase --> EngineeringObservation
  RemoveWishlistLineUseCase --> IEngineeringWishlistRepository
  ShipLockerStock --> StockLine
  ShipModule --> ModuleEngineering
  ShoppingLine --> LineEngineer
  ShoppingList --> Blueprint
  ShoppingList --> BlueprintGrade
  ShoppingList --> BlueprintIngredient
  ShoppingList --> CommanderEngineering
  ShoppingList --> LineEngineer
  ShoppingList --> MaterialTrade
  ShoppingList --> MaterialTrader
  ShoppingList --> ShoppingLine
  ShoppingList --> ShoppingMaterial
  ShoppingList --> TraderMaterial
  ShoppingList --> WishlistLine
  UpdateWishlistLineUseCase --> IEngineeringCatalogue
  UpdateWishlistLineUseCase --> IEngineeringWishlistRepository
  UpdateWishlistLineUseCase --> Blueprint
  UpdateWishlistLineUseCase --> WishlistLine
  WishlistChangeRequest --> Blueprint
  WishlistLine --> Blueprint
  WishlistLine --> NewWishlistLine
  WishlistLineRequest --> Blueprint
  WishlistLineRequest --> NewWishlistLine
```

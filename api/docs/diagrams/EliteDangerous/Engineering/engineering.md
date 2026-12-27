# EliteDangerous / Engineering

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  CraftWishRequest["CraftWishRequest"]
  EngineeringController["EngineeringController"]
  EngineeringStateRequest["EngineeringStateRequest"]
  WishlistChangeRequest["WishlistChangeRequest"]
  WishlistLineRequest["WishlistLineRequest"]
  end
  subgraph Application
  AddWishlistLineUseCase["AddWishlistLineUseCase"]
  ICommanderEngineeringRepository(["ICommanderEngineeringRepository"])
  ICraftWishRepository(["ICraftWishRepository"])
  IEngineeringCatalogue(["IEngineeringCatalogue"])
  IEngineeringWishlistRepository(["IEngineeringWishlistRepository"])
  IMaterialTraderSource(["IMaterialTraderSource"])
  ListCraftRecipesUseCase["ListCraftRecipesUseCase"]
  ListCraftWishesUseCase["ListCraftWishesUseCase"]
  ListEngineerPlansUseCase["ListEngineerPlansUseCase"]
  ListEngineeringFleetUseCase["ListEngineeringFleetUseCase"]
  ListEngineeringStatesUseCase["ListEngineeringStatesUseCase"]
  ListNearestTradersUseCase["ListNearestTradersUseCase"]
  ListShipBlueprintsUseCase["ListShipBlueprintsUseCase"]
  ListShoppingListsUseCase["ListShoppingListsUseCase"]
  ListStoredItemsUseCase["ListStoredItemsUseCase"]
  ListWishlistUseCase["ListWishlistUseCase"]
  NearestTraderFinder["NearestTraderFinder"]
  RecordEngineeringStateUseCase["RecordEngineeringStateUseCase"]
  RemoveWishlistLineUseCase["RemoveWishlistLineUseCase"]
  SaveCraftWishUseCase["SaveCraftWishUseCase"]
  ShoppingListReader["ShoppingListReader"]
  UpdateWishlistLineUseCase["UpdateWishlistLineUseCase"]
  end
  subgraph Domain
  Blueprint["Blueprint"]
  BlueprintEffect["BlueprintEffect"]
  BlueprintGrade["BlueprintGrade"]
  BlueprintIndex["BlueprintIndex"]
  BlueprintIngredient["BlueprintIngredient"]
  CargoStock["CargoStock"]
  CommanderEngineering["CommanderEngineering"]
  CommanderShip["CommanderShip"]
  CraftRecipe["CraftRecipe"]
  CraftWish["CraftWish"]
  Engineer["Engineer"]
  EngineerCard["EngineerCard"]
  EngineerPlan["EngineerPlan"]
  EngineerProgress["EngineerProgress"]
  EngineerStanding["EngineerStanding"]
  EngineerStandings["EngineerStandings"]
  EngineerStep["EngineerStep"]
  EngineerUnlock["EngineerUnlock"]
  EngineerVisit["EngineerVisit"]
  EngineeringFleet["EngineeringFleet"]
  EngineeringObservation["EngineeringObservation"]
  EngineeringTargets["EngineeringTargets"]
  FleetModule["FleetModule"]
  FleetShip["FleetShip"]
  GalacticPosition["GalacticPosition"]
  LineEngineer["LineEngineer"]
  MaterialStock["MaterialStock"]
  MaterialTrade["MaterialTrade"]
  MaterialTrader["MaterialTrader"]
  ModuleEngineering["ModuleEngineering"]
  ModuleInfo["ModuleInfo"]
  ModuleModifier["ModuleModifier"]
  NearestTrader["NearestTrader"]
  NewWishlistLine["NewWishlistLine"]
  ShipLockerStock["ShipLockerStock"]
  ShipModule["ShipModule"]
  ShoppingCraft["ShoppingCraft"]
  ShoppingLine["ShoppingLine"]
  ShoppingList["ShoppingList"]
  ShoppingMaterial["ShoppingMaterial"]
  ShoppingReferences["ShoppingReferences"]
  SoldShip["SoldShip"]
  StockLine["StockLine"]
  StoredItem["StoredItem"]
  TradeSide["TradeSide"]
  TraderMaterial["TraderMaterial"]
  UnlockItem["UnlockItem"]
  WishlistLine["WishlistLine"]
  end
  subgraph Infrastructure
  PostgresCommanderEngineeringRepository["PostgresCommanderEngineeringRepository"]
  PostgresCraftWishRepository["PostgresCraftWishRepository"]
  PostgresEngineeringCatalogue["PostgresEngineeringCatalogue"]
  PostgresEngineeringWishlistRepository["PostgresEngineeringWishlistRepository"]
  SpanshMaterialTraderSource["SpanshMaterialTraderSource"]
  end
  AddWishlistLineUseCase --> IEngineeringCatalogue
  AddWishlistLineUseCase --> IEngineeringWishlistRepository
  AddWishlistLineUseCase --> BlueprintIndex
  AddWishlistLineUseCase --> NewWishlistLine
  AddWishlistLineUseCase --> WishlistLine
  Blueprint --> BlueprintGrade
  BlueprintGrade --> BlueprintEffect
  BlueprintGrade --> BlueprintIngredient
  BlueprintIndex --> Blueprint
  CargoStock --> EngineerProgress
  CargoStock --> StockLine
  CommanderEngineering --> CargoStock
  CommanderEngineering --> CommanderShip
  CommanderEngineering --> EngineerStandings
  CommanderEngineering --> EngineeringObservation
  CommanderEngineering --> MaterialStock
  CommanderEngineering --> ShipLockerStock
  CommanderEngineering --> StockLine
  CommanderShip --> ShipModule
  CraftRecipe --> BlueprintEffect
  CraftRecipe --> BlueprintIngredient
  CraftRecipe --> CraftWish
  CraftWish --> CraftRecipe
  CraftWishRequest --> CraftWish
  Engineer --> GalacticPosition
  Engineer --> BlueprintIngredient
  EngineerCard --> Engineer
  EngineerCard --> EngineerProgress
  EngineerCard --> EngineerStanding
  EngineerCard --> EngineerStep
  EngineerCard --> GalacticPosition
  EngineerCard --> UnlockItem
  EngineerPlan --> CommanderEngineering
  EngineerPlan --> Engineer
  EngineerPlan --> EngineerCard
  EngineerPlan --> EngineerProgress
  EngineerPlan --> EngineerStep
  EngineerPlan --> EngineerUnlock
  EngineerPlan --> EngineerVisit
  EngineerPlan --> GalacticPosition
  EngineerPlan --> LineEngineer
  EngineerPlan --> ShoppingCraft
  EngineerPlan --> ShoppingList
  EngineerPlan --> StockLine
  EngineerStandings --> EngineerStanding
  EngineerUnlock --> Engineer
  EngineerUnlock --> ShoppingCraft
  EngineerVisit --> Engineer
  EngineerVisit --> ShoppingCraft
  EngineeringController --> AddWishlistLineUseCase
  EngineeringController --> ListCraftRecipesUseCase
  EngineeringController --> ListCraftWishesUseCase
  EngineeringController --> ListEngineerPlansUseCase
  EngineeringController --> ListEngineeringFleetUseCase
  EngineeringController --> ListEngineeringStatesUseCase
  EngineeringController --> ListNearestTradersUseCase
  EngineeringController --> ListShipBlueprintsUseCase
  EngineeringController --> ListShoppingListsUseCase
  EngineeringController --> ListStoredItemsUseCase
  EngineeringController --> ListWishlistUseCase
  EngineeringController --> RecordEngineeringStateUseCase
  EngineeringController --> RemoveWishlistLineUseCase
  EngineeringController --> SaveCraftWishUseCase
  EngineeringController --> UpdateWishlistLineUseCase
  EngineeringController --> Blueprint
  EngineeringController --> CommanderEngineering
  EngineeringController --> CraftRecipe
  EngineeringController --> CraftWish
  EngineeringController --> EngineerPlan
  EngineeringController --> EngineeringFleet
  EngineeringController --> GalacticPosition
  EngineeringController --> NearestTrader
  EngineeringController --> ShoppingList
  EngineeringController --> StoredItem
  EngineeringController --> WishlistLine
  EngineeringFleet --> BlueprintIndex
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
  ICraftWishRepository --> CraftWish
  IEngineeringCatalogue --> Blueprint
  IEngineeringCatalogue --> CraftRecipe
  IEngineeringCatalogue --> Engineer
  IEngineeringCatalogue --> ModuleInfo
  IEngineeringCatalogue --> StoredItem
  IEngineeringCatalogue --> TraderMaterial
  IEngineeringWishlistRepository --> NewWishlistLine
  IEngineeringWishlistRepository --> WishlistLine
  IMaterialTraderSource --> GalacticPosition
  IMaterialTraderSource --> NearestTrader
  LineEngineer --> EngineerProgress
  LineEngineer --> EngineerStanding
  ListCraftRecipesUseCase --> IEngineeringCatalogue
  ListCraftRecipesUseCase --> CraftRecipe
  ListCraftWishesUseCase --> ICraftWishRepository
  ListCraftWishesUseCase --> CraftWish
  ListEngineerPlansUseCase --> ICommanderEngineeringRepository
  ListEngineerPlansUseCase --> IEngineeringCatalogue
  ListEngineerPlansUseCase --> ShoppingListReader
  ListEngineerPlansUseCase --> EngineerPlan
  ListEngineerPlansUseCase --> GalacticPosition
  ListEngineeringFleetUseCase --> ICommanderEngineeringRepository
  ListEngineeringFleetUseCase --> IEngineeringCatalogue
  ListEngineeringFleetUseCase --> BlueprintIndex
  ListEngineeringFleetUseCase --> EngineeringFleet
  ListEngineeringStatesUseCase --> ICommanderEngineeringRepository
  ListEngineeringStatesUseCase --> CommanderEngineering
  ListNearestTradersUseCase --> NearestTraderFinder
  ListNearestTradersUseCase --> ShoppingListReader
  ListNearestTradersUseCase --> GalacticPosition
  ListNearestTradersUseCase --> NearestTrader
  ListShipBlueprintsUseCase --> IEngineeringCatalogue
  ListShipBlueprintsUseCase --> Blueprint
  ListShoppingListsUseCase --> ShoppingListReader
  ListShoppingListsUseCase --> ShoppingList
  ListStoredItemsUseCase --> IEngineeringCatalogue
  ListStoredItemsUseCase --> StoredItem
  ListWishlistUseCase --> IEngineeringWishlistRepository
  ListWishlistUseCase --> WishlistLine
  MaterialStock --> StockLine
  MaterialTrade --> TradeSide
  MaterialTrader --> TraderMaterial
  MaterialTrader --> MaterialTrade
  MaterialTrader --> TradeSide
  ModuleEngineering --> Engineer
  ModuleEngineering --> ModuleModifier
  NearestTraderFinder --> IMaterialTraderSource
  NearestTraderFinder --> GalacticPosition
  NearestTraderFinder --> NearestTrader
  NewWishlistLine --> Blueprint
  NewWishlistLine --> BlueprintIndex
  NewWishlistLine --> EngineeringTargets
  PostgresCommanderEngineeringRepository -.-> ICommanderEngineeringRepository
  PostgresCommanderEngineeringRepository --> CargoStock
  PostgresCommanderEngineeringRepository --> CommanderEngineering
  PostgresCommanderEngineeringRepository --> CommanderShip
  PostgresCommanderEngineeringRepository --> EngineerStandings
  PostgresCommanderEngineeringRepository --> MaterialStock
  PostgresCommanderEngineeringRepository --> ShipLockerStock
  PostgresCommanderEngineeringRepository --> ShipModule
  PostgresCraftWishRepository -.-> ICraftWishRepository
  PostgresCraftWishRepository --> CraftWish
  PostgresEngineeringCatalogue -.-> IEngineeringCatalogue
  PostgresEngineeringCatalogue --> Blueprint
  PostgresEngineeringCatalogue --> BlueprintEffect
  PostgresEngineeringCatalogue --> BlueprintGrade
  PostgresEngineeringCatalogue --> BlueprintIngredient
  PostgresEngineeringCatalogue --> CraftRecipe
  PostgresEngineeringCatalogue --> Engineer
  PostgresEngineeringCatalogue --> GalacticPosition
  PostgresEngineeringCatalogue --> ModuleInfo
  PostgresEngineeringCatalogue --> StoredItem
  PostgresEngineeringCatalogue --> TraderMaterial
  PostgresEngineeringWishlistRepository -.-> IEngineeringWishlistRepository
  PostgresEngineeringWishlistRepository --> Blueprint
  PostgresEngineeringWishlistRepository --> NewWishlistLine
  PostgresEngineeringWishlistRepository --> WishlistLine
  RecordEngineeringStateUseCase --> ICommanderEngineeringRepository
  RecordEngineeringStateUseCase --> CommanderEngineering
  RecordEngineeringStateUseCase --> EngineeringObservation
  RemoveWishlistLineUseCase --> IEngineeringWishlistRepository
  SaveCraftWishUseCase --> ICraftWishRepository
  SaveCraftWishUseCase --> IEngineeringCatalogue
  SaveCraftWishUseCase --> CraftWish
  ShipLockerStock --> StockLine
  ShipModule --> ModuleEngineering
  ShoppingCraft --> LineEngineer
  ShoppingCraft --> StockLine
  ShoppingLine --> LineEngineer
  ShoppingLine --> StockLine
  ShoppingList --> Blueprint
  ShoppingList --> BlueprintGrade
  ShoppingList --> BlueprintIngredient
  ShoppingList --> CommanderEngineering
  ShoppingList --> CraftWish
  ShoppingList --> EngineerStanding
  ShoppingList --> LineEngineer
  ShoppingList --> MaterialTrade
  ShoppingList --> MaterialTrader
  ShoppingList --> ShoppingCraft
  ShoppingList --> ShoppingLine
  ShoppingList --> ShoppingMaterial
  ShoppingList --> ShoppingReferences
  ShoppingList --> StockLine
  ShoppingList --> WishlistLine
  ShoppingListReader --> ICommanderEngineeringRepository
  ShoppingListReader --> ICraftWishRepository
  ShoppingListReader --> IEngineeringCatalogue
  ShoppingListReader --> IEngineeringWishlistRepository
  ShoppingListReader --> BlueprintIndex
  ShoppingListReader --> ShoppingList
  ShoppingListReader --> ShoppingReferences
  ShoppingReferences --> BlueprintIndex
  ShoppingReferences --> CraftRecipe
  ShoppingReferences --> TraderMaterial
  SpanshMaterialTraderSource -.-> IMaterialTraderSource
  SpanshMaterialTraderSource --> GalacticPosition
  SpanshMaterialTraderSource --> NearestTrader
  UpdateWishlistLineUseCase --> IEngineeringCatalogue
  UpdateWishlistLineUseCase --> IEngineeringWishlistRepository
  UpdateWishlistLineUseCase --> Blueprint
  UpdateWishlistLineUseCase --> BlueprintIndex
  UpdateWishlistLineUseCase --> WishlistLine
  WishlistChangeRequest --> Blueprint
  WishlistLine --> Blueprint
  WishlistLine --> NewWishlistLine
  WishlistLineRequest --> Blueprint
  WishlistLineRequest --> NewWishlistLine
```

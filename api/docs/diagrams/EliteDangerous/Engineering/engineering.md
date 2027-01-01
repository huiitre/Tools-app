# EliteDangerous / Engineering

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  AutomaticRollsRequest["AutomaticRollsRequest"]
  CraftWishRequest["CraftWishRequest"]
  EngineeringController["EngineeringController"]
  WishlistChangeRequest["WishlistChangeRequest"]
  WishlistLineRequest["WishlistLineRequest"]
  end
  subgraph Application
  AddWishlistLineUseCase["AddWishlistLineUseCase"]
  ICraftWishRepository(["ICraftWishRepository"])
  IEngineeringCatalogue(["IEngineeringCatalogue"])
  IEngineeringWishlistRepository(["IEngineeringWishlistRepository"])
  IMaterialTraderSource(["IMaterialTraderSource"])
  ITradeMemory(["ITradeMemory"])
  ITradePlanner(["ITradePlanner"])
  ListCraftRecipesUseCase["ListCraftRecipesUseCase"]
  ListCraftWishesUseCase["ListCraftWishesUseCase"]
  ListEngineerPlansUseCase["ListEngineerPlansUseCase"]
  ListEngineeringFleetUseCase["ListEngineeringFleetUseCase"]
  ListNearestTradersUseCase["ListNearestTradersUseCase"]
  ListShipBlueprintsUseCase["ListShipBlueprintsUseCase"]
  ListShoppingListsUseCase["ListShoppingListsUseCase"]
  ListStoredItemsUseCase["ListStoredItemsUseCase"]
  ListWishlistUseCase["ListWishlistUseCase"]
  NearestTraderFinder["NearestTraderFinder"]
  PreviewAutomaticRollsUseCase["PreviewAutomaticRollsUseCase"]
  RemoveWishlistLineUseCase["RemoveWishlistLineUseCase"]
  SaveCraftWishUseCase["SaveCraftWishUseCase"]
  ShoppingListReader["ShoppingListReader"]
  ShoppingView["ShoppingView"]
  UpdateWishlistLineUseCase["UpdateWishlistLineUseCase"]
  WishlistRollsReader["WishlistRollsReader"]
  end
  subgraph Domain
  AnnouncedTrades["AnnouncedTrades"]
  Blueprint["Blueprint"]
  BlueprintEffect["BlueprintEffect"]
  BlueprintGrade["BlueprintGrade"]
  BlueprintIndex["BlueprintIndex"]
  BlueprintIngredient["BlueprintIngredient"]
  CraftRecipe["CraftRecipe"]
  CraftWish["CraftWish"]
  Engineer["Engineer"]
  EngineerCard["EngineerCard"]
  EngineerPlan["EngineerPlan"]
  EngineerStep["EngineerStep"]
  EngineerUnlock["EngineerUnlock"]
  EngineerVisit["EngineerVisit"]
  EngineeringFleet["EngineeringFleet"]
  EngineeringTargets["EngineeringTargets"]
  FleetModule["FleetModule"]
  FleetShip["FleetShip"]
  GalacticPosition["GalacticPosition"]
  LineEngineer["LineEngineer"]
  MaterialTrade["MaterialTrade"]
  MissingMaterial["MissingMaterial"]
  ModuleInfo["ModuleInfo"]
  NearestTrader["NearestTrader"]
  NewWishlistLine["NewWishlistLine"]
  PlannedRolls["PlannedRolls"]
  PossibleTrade["PossibleTrade"]
  Readiness["Readiness"]
  ReadinessStatus["ReadinessStatus"]
  RollPlan["RollPlan"]
  ShoppingCraft["ShoppingCraft"]
  ShoppingLine["ShoppingLine"]
  ShoppingList["ShoppingList"]
  ShoppingMaterial["ShoppingMaterial"]
  ShoppingNeeds["ShoppingNeeds"]
  ShoppingReferences["ShoppingReferences"]
  StoredItem["StoredItem"]
  TradePlan["TradePlan"]
  TradeProblem["TradeProblem"]
  TradeSide["TradeSide"]
  TraderMaterial["TraderMaterial"]
  UnlockItem["UnlockItem"]
  WishlistLine["WishlistLine"]
  Work["Work"]
  WorkAllocator["WorkAllocator"]
  WorkStep["WorkStep"]
  end
  subgraph Infrastructure
  InMemoryTradeMemory["InMemoryTradeMemory"]
  OrToolsTradePlanner["OrToolsTradePlanner"]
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
  AnnouncedTrades --> MaterialTrade
  AnnouncedTrades --> TradeProblem
  AutomaticRollsRequest --> Blueprint
  Blueprint --> BlueprintGrade
  BlueprintGrade --> Blueprint
  BlueprintGrade --> BlueprintEffect
  BlueprintGrade --> BlueprintIngredient
  BlueprintIndex --> Blueprint
  CraftRecipe --> BlueprintEffect
  CraftRecipe --> BlueprintIngredient
  CraftRecipe --> CraftWish
  CraftWish --> CraftRecipe
  CraftWishRequest --> CraftWish
  Engineer --> GalacticPosition
  Engineer --> BlueprintIngredient
  EngineerCard --> Engineer
  EngineerCard --> EngineerStep
  EngineerCard --> GalacticPosition
  EngineerCard --> UnlockItem
  EngineerPlan --> Engineer
  EngineerPlan --> EngineerCard
  EngineerPlan --> EngineerStep
  EngineerPlan --> EngineerUnlock
  EngineerPlan --> EngineerVisit
  EngineerPlan --> GalacticPosition
  EngineerPlan --> LineEngineer
  EngineerPlan --> Readiness
  EngineerPlan --> ReadinessStatus
  EngineerPlan --> ShoppingCraft
  EngineerPlan --> ShoppingList
  EngineerUnlock --> Engineer
  EngineerUnlock --> ShoppingCraft
  EngineerVisit --> Engineer
  EngineerVisit --> ShoppingCraft
  EngineeringController --> AddWishlistLineUseCase
  EngineeringController --> ListCraftRecipesUseCase
  EngineeringController --> ListCraftWishesUseCase
  EngineeringController --> ListEngineerPlansUseCase
  EngineeringController --> ListEngineeringFleetUseCase
  EngineeringController --> ListNearestTradersUseCase
  EngineeringController --> ListShipBlueprintsUseCase
  EngineeringController --> ListShoppingListsUseCase
  EngineeringController --> ListStoredItemsUseCase
  EngineeringController --> ListWishlistUseCase
  EngineeringController --> PreviewAutomaticRollsUseCase
  EngineeringController --> RemoveWishlistLineUseCase
  EngineeringController --> SaveCraftWishUseCase
  EngineeringController --> UpdateWishlistLineUseCase
  EngineeringController --> Blueprint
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
  EngineeringFleet --> EngineeringTargets
  EngineeringFleet --> FleetModule
  EngineeringFleet --> FleetShip
  EngineeringFleet --> ModuleInfo
  FleetModule --> Blueprint
  FleetShip --> Blueprint
  FleetShip --> FleetModule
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
  ITradeMemory --> AnnouncedTrades
  ITradePlanner --> TradePlan
  ITradePlanner --> TradeProblem
  InMemoryTradeMemory -.-> ITradeMemory
  InMemoryTradeMemory --> AnnouncedTrades
  ListCraftRecipesUseCase --> IEngineeringCatalogue
  ListCraftRecipesUseCase --> CraftRecipe
  ListCraftWishesUseCase --> ICraftWishRepository
  ListCraftWishesUseCase --> CraftWish
  ListEngineerPlansUseCase --> IEngineeringCatalogue
  ListEngineerPlansUseCase --> ShoppingListReader
  ListEngineerPlansUseCase --> EngineerPlan
  ListEngineerPlansUseCase --> GalacticPosition
  ListEngineeringFleetUseCase --> IEngineeringCatalogue
  ListEngineeringFleetUseCase --> BlueprintIndex
  ListEngineeringFleetUseCase --> EngineeringFleet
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
  ListWishlistUseCase --> WishlistRollsReader
  ListWishlistUseCase --> WishlistLine
  MaterialTrade --> TradeSide
  MaterialTrade --> TraderMaterial
  NearestTraderFinder --> IMaterialTraderSource
  NearestTraderFinder --> GalacticPosition
  NearestTraderFinder --> NearestTrader
  NewWishlistLine --> Blueprint
  NewWishlistLine --> BlueprintIndex
  NewWishlistLine --> EngineeringTargets
  OrToolsTradePlanner -.-> ITradePlanner
  OrToolsTradePlanner --> PossibleTrade
  OrToolsTradePlanner --> TradePlan
  OrToolsTradePlanner --> TradeProblem
  OrToolsTradePlanner --> Work
  PossibleTrade --> TraderMaterial
  PossibleTrade --> MaterialTrade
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
  PreviewAutomaticRollsUseCase --> IEngineeringCatalogue
  PreviewAutomaticRollsUseCase --> IEngineeringWishlistRepository
  PreviewAutomaticRollsUseCase --> WishlistRollsReader
  PreviewAutomaticRollsUseCase --> Blueprint
  PreviewAutomaticRollsUseCase --> BlueprintIndex
  Readiness --> MissingMaterial
  RemoveWishlistLineUseCase --> IEngineeringWishlistRepository
  RollPlan --> Blueprint
  RollPlan --> BlueprintIndex
  RollPlan --> PlannedRolls
  RollPlan --> WishlistLine
  SaveCraftWishUseCase --> ICraftWishRepository
  SaveCraftWishUseCase --> IEngineeringCatalogue
  SaveCraftWishUseCase --> CraftWish
  ShoppingCraft --> LineEngineer
  ShoppingCraft --> Readiness
  ShoppingLine --> LineEngineer
  ShoppingLine --> Readiness
  ShoppingList --> MaterialTrade
  ShoppingList --> ShoppingCraft
  ShoppingList --> ShoppingLine
  ShoppingList --> ShoppingMaterial
  ShoppingListReader --> ICraftWishRepository
  ShoppingListReader --> IEngineeringCatalogue
  ShoppingListReader --> IEngineeringWishlistRepository
  ShoppingListReader --> ITradeMemory
  ShoppingListReader --> ITradePlanner
  ShoppingListReader --> AnnouncedTrades
  ShoppingListReader --> BlueprintIndex
  ShoppingListReader --> ShoppingList
  ShoppingListReader --> ShoppingNeeds
  ShoppingListReader --> ShoppingReferences
  ShoppingMaterial --> Readiness
  ShoppingNeeds --> TradeProblem
  ShoppingNeeds --> Blueprint
  ShoppingNeeds --> BlueprintGrade
  ShoppingNeeds --> BlueprintIngredient
  ShoppingNeeds --> CraftWish
  ShoppingNeeds --> LineEngineer
  ShoppingNeeds --> MaterialTrade
  ShoppingNeeds --> Readiness
  ShoppingNeeds --> RollPlan
  ShoppingNeeds --> ShoppingCraft
  ShoppingNeeds --> ShoppingLine
  ShoppingNeeds --> ShoppingList
  ShoppingNeeds --> ShoppingMaterial
  ShoppingNeeds --> ShoppingReferences
  ShoppingNeeds --> TradePlan
  ShoppingNeeds --> WishlistLine
  ShoppingNeeds --> Work
  ShoppingNeeds --> WorkAllocator
  ShoppingNeeds --> WorkStep
  ShoppingReferences --> BlueprintIndex
  ShoppingReferences --> CraftRecipe
  ShoppingReferences --> TraderMaterial
  SpanshMaterialTraderSource -.-> IMaterialTraderSource
  SpanshMaterialTraderSource --> GalacticPosition
  SpanshMaterialTraderSource --> NearestTrader
  TradePlan --> MaterialTrade
  TradePlan --> Work
  TradeProblem --> TraderMaterial
  TradeProblem --> Work
  TradeProblem --> MaterialTrade
  TradeProblem --> PossibleTrade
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
  WishlistRollsReader --> IEngineeringCatalogue
  WishlistRollsReader --> IEngineeringWishlistRepository
  WishlistRollsReader --> BlueprintIndex
  WishlistRollsReader --> RollPlan
  WishlistRollsReader --> WishlistLine
  Work --> WorkStep
  WorkAllocator --> TradePlan
  WorkAllocator --> BlueprintIngredient
  WorkAllocator --> MissingMaterial
  WorkAllocator --> Readiness
  WorkAllocator --> ReadinessStatus
  WorkAllocator --> Work
  WorkStep --> BlueprintIngredient
```

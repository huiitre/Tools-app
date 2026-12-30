# EliteDangerous / Outfitting

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  EvaluateBuildRequest["EvaluateBuildRequest"]
  ModuleSellersRequest["ModuleSellersRequest"]
  NewShipBuildRequest["NewShipBuildRequest"]
  OutfittingController["OutfittingController"]
  ShipBuildChangeRequest["ShipBuildChangeRequest"]
  end
  subgraph Application
  AddShipBuildUseCase["AddShipBuildUseCase"]
  BuildWishlist["BuildWishlist"]
  DeleteShipBuildUseCase["DeleteShipBuildUseCase"]
  EvaluateBuildUseCase["EvaluateBuildUseCase"]
  FleetShipReader["FleetShipReader"]
  GetFleetShipUseCase["GetFleetShipUseCase"]
  GetStockShipUseCase["GetStockShipUseCase"]
  IModuleSellerSource(["IModuleSellerSource"])
  IOutfittingCatalogue(["IOutfittingCatalogue"])
  IShipBuildRepository(["IShipBuildRepository"])
  ListModuleSellersUseCase["ListModuleSellersUseCase"]
  ListShipBuildsUseCase["ListShipBuildsUseCase"]
  ListShipOffersUseCase["ListShipOffersUseCase"]
  ListSlotModulesUseCase["ListSlotModulesUseCase"]
  ModuleSellerFinder["ModuleSellerFinder"]
  ShipModelFinder["ShipModelFinder"]
  UpdateShipBuildUseCase["UpdateShipBuildUseCase"]
  end
  subgraph Domain
  BuildEngineering["BuildEngineering"]
  BuildModule["BuildModule"]
  BuildSheet["BuildSheet"]
  BuildSlot["BuildSlot"]
  ByDamageType["ByDamageType"]
  ChangeMethod["ChangeMethod"]
  DamageShares["DamageShares"]
  EffectSet["EffectSet"]
  EngineeredModule["EngineeredModule"]
  EngineeringEffects["EngineeringEffects"]
  FittedModule["FittedModule"]
  HullStatistics["HullStatistics"]
  JumpDrive["JumpDrive"]
  JumpStatistics["JumpStatistics"]
  MassStatistics["MassStatistics"]
  ModuleSeller["ModuleSeller"]
  ModuleSellers["ModuleSellers"]
  MotionStatistics["MotionStatistics"]
  NewShipBuild["NewShipBuild"]
  OutfittingModule["OutfittingModule"]
  OutfittingReference["OutfittingReference"]
  OutfittingStation["OutfittingStation"]
  PowerStatistics["PowerStatistics"]
  PreEngineering["PreEngineering"]
  ShieldStatistics["ShieldStatistics"]
  ShipBuild["ShipBuild"]
  ShipCalculator["ShipCalculator"]
  ShipModel["ShipModel"]
  ShipOffer["ShipOffer"]
  ShipSlot["ShipSlot"]
  ShipStatistics["ShipStatistics"]
  SlotKind["SlotKind"]
  SlotRules["SlotRules"]
  SoughtModule["SoughtModule"]
  WeaponLine["WeaponLine"]
  WeaponStatistics["WeaponStatistics"]
  end
  subgraph Infrastructure
  ModuleNameRow["ModuleNameRow"]
  OutfittingReferenceReader["OutfittingReferenceReader"]
  OutfittingRow["OutfittingRow"]
  PostgresOutfittingCatalogue["PostgresOutfittingCatalogue"]
  PostgresShipBuildRepository["PostgresShipBuildRepository"]
  SpanshModuleSellerSource["SpanshModuleSellerSource"]
  end
  AddShipBuildUseCase --> BuildWishlist
  AddShipBuildUseCase --> IOutfittingCatalogue
  AddShipBuildUseCase --> IShipBuildRepository
  AddShipBuildUseCase --> NewShipBuild
  AddShipBuildUseCase --> ShipBuild
  BuildModule --> BuildEngineering
  BuildSheet --> ShipStatistics
  BuildSheet --> BuildEngineering
  BuildSheet --> BuildModule
  BuildSheet --> BuildSlot
  BuildSheet --> EngineeredModule
  BuildSheet --> FittedModule
  BuildSheet --> OutfittingModule
  BuildSheet --> OutfittingReference
  BuildSheet --> ShipCalculator
  BuildSheet --> ShipModel
  BuildSheet --> SlotRules
  BuildSlot --> FittedModule
  BuildWishlist --> BuildModule
  BuildWishlist --> ShipBuild
  DeleteShipBuildUseCase --> IShipBuildRepository
  EffectSet --> DamageShares
  EngineeredModule --> BuildEngineering
  EngineeredModule --> DamageShares
  EngineeredModule --> EffectSet
  EngineeredModule --> EngineeringEffects
  EngineeredModule --> OutfittingModule
  EngineeredModule --> PreEngineering
  EngineeringEffects --> EffectSet
  EvaluateBuildRequest --> BuildModule
  EvaluateBuildUseCase --> IOutfittingCatalogue
  EvaluateBuildUseCase --> BuildModule
  EvaluateBuildUseCase --> BuildSheet
  FittedModule --> BuildEngineering
  FittedModule --> OutfittingModule
  FleetShipReader --> IOutfittingCatalogue
  FleetShipReader --> BuildSheet
  FleetShipReader --> ShipBuild
  GetFleetShipUseCase --> FleetShipReader
  GetFleetShipUseCase --> BuildSheet
  GetStockShipUseCase --> IOutfittingCatalogue
  GetStockShipUseCase --> BuildModule
  GetStockShipUseCase --> BuildSheet
  HullStatistics --> ByDamageType
  IModuleSellerSource --> OutfittingStation
  IModuleSellerSource --> SoughtModule
  IOutfittingCatalogue --> OutfittingReference
  IShipBuildRepository --> BuildModule
  IShipBuildRepository --> NewShipBuild
  IShipBuildRepository --> ShipBuild
  JumpStatistics --> JumpDrive
  ListModuleSellersUseCase --> IOutfittingCatalogue
  ListModuleSellersUseCase --> ModuleSellerFinder
  ListModuleSellersUseCase --> ModuleSellers
  ListShipBuildsUseCase --> IShipBuildRepository
  ListShipBuildsUseCase --> ShipBuild
  ListShipOffersUseCase --> IOutfittingCatalogue
  ListShipOffersUseCase --> ShipOffer
  ListSlotModulesUseCase --> IOutfittingCatalogue
  ListSlotModulesUseCase --> FittedModule
  ListSlotModulesUseCase --> SlotRules
  ModuleSeller --> OutfittingStation
  ModuleSeller --> SoughtModule
  ModuleSellerFinder --> IModuleSellerSource
  ModuleSellerFinder --> ModuleSeller
  ModuleSellerFinder --> ModuleSellers
  ModuleSellerFinder --> OutfittingStation
  ModuleSellerFinder --> SoughtModule
  ModuleSellers --> ModuleSeller
  NewShipBuild --> BuildModule
  NewShipBuild --> OutfittingModule
  NewShipBuildRequest --> BuildModule
  OutfittingController --> AddShipBuildUseCase
  OutfittingController --> DeleteShipBuildUseCase
  OutfittingController --> EvaluateBuildUseCase
  OutfittingController --> GetFleetShipUseCase
  OutfittingController --> GetStockShipUseCase
  OutfittingController --> ListModuleSellersUseCase
  OutfittingController --> ListShipBuildsUseCase
  OutfittingController --> ListShipOffersUseCase
  OutfittingController --> ListSlotModulesUseCase
  OutfittingController --> UpdateShipBuildUseCase
  OutfittingController --> BuildSheet
  OutfittingController --> FittedModule
  OutfittingController --> ModuleSellers
  OutfittingController --> NewShipBuild
  OutfittingController --> ShipBuild
  OutfittingController --> ShipOffer
  OutfittingModule --> SlotKind
  OutfittingModule --> DamageShares
  OutfittingModule --> PreEngineering
  OutfittingReference --> EngineeringEffects
  OutfittingReference --> OutfittingModule
  OutfittingReference --> ShipModel
  OutfittingReference --> ShipOffer
  OutfittingReference --> SoughtModule
  OutfittingReferenceReader --> DamageShares
  OutfittingReferenceReader --> EffectSet
  OutfittingReferenceReader --> EngineeringEffects
  OutfittingReferenceReader --> OutfittingModule
  OutfittingReferenceReader --> OutfittingReference
  OutfittingReferenceReader --> PreEngineering
  OutfittingReferenceReader --> ShipModel
  OutfittingReferenceReader --> ShipSlot
  PostgresOutfittingCatalogue -.-> IOutfittingCatalogue
  PostgresOutfittingCatalogue --> OutfittingReference
  PostgresShipBuildRepository -.-> IShipBuildRepository
  PostgresShipBuildRepository --> BuildModule
  PostgresShipBuildRepository --> NewShipBuild
  PostgresShipBuildRepository --> ShipBuild
  ShieldStatistics --> ByDamageType
  ShipBuild --> BuildEngineering
  ShipBuild --> BuildModule
  ShipBuild --> ShipModel
  ShipBuildChangeRequest --> BuildModule
  ShipCalculator --> ByDamageType
  ShipCalculator --> DamageShares
  ShipCalculator --> EngineeredModule
  ShipCalculator --> HullStatistics
  ShipCalculator --> JumpDrive
  ShipCalculator --> JumpStatistics
  ShipCalculator --> MassStatistics
  ShipCalculator --> MotionStatistics
  ShipCalculator --> PowerStatistics
  ShipCalculator --> ShieldStatistics
  ShipCalculator --> ShipModel
  ShipCalculator --> ShipSlot
  ShipCalculator --> ShipStatistics
  ShipCalculator --> WeaponLine
  ShipCalculator --> WeaponStatistics
  ShipModel --> ShipSlot
  ShipModelFinder --> OutfittingReference
  ShipModelFinder --> ShipModel
  ShipSlot --> SlotKind
  ShipStatistics --> HullStatistics
  ShipStatistics --> JumpStatistics
  ShipStatistics --> MassStatistics
  ShipStatistics --> MotionStatistics
  ShipStatistics --> PowerStatistics
  ShipStatistics --> ShieldStatistics
  ShipStatistics --> WeaponStatistics
  SlotRules --> OutfittingModule
  SlotRules --> ShipModel
  SlotRules --> ShipSlot
  SpanshModuleSellerSource -.-> IModuleSellerSource
  SpanshModuleSellerSource --> OutfittingStation
  SpanshModuleSellerSource --> SoughtModule
  UpdateShipBuildUseCase --> BuildWishlist
  UpdateShipBuildUseCase --> IShipBuildRepository
  UpdateShipBuildUseCase --> BuildModule
  UpdateShipBuildUseCase --> ShipBuild
  WeaponStatistics --> DamageShares
  WeaponStatistics --> WeaponLine
```

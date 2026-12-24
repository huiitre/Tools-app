# EliteDangerous / Extraction

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Application
  EliteCatalogue["EliteCatalogue"]
  EliteDataMerger["EliteDataMerger"]
  EliteEngineer["EliteEngineer"]
  EliteItem["EliteItem"]
  EliteModule["EliteModule"]
  EliteOutfittingEntry["EliteOutfittingEntry"]
  EliteRecipe["EliteRecipe"]
  EliteRecipeCodes["EliteRecipeCodes"]
  EliteSourceData["EliteSourceData"]
  IEliteDataSource(["IEliteDataSource"])
  ItemFamily["ItemFamily"]
  OutfittingKind["OutfittingKind"]
  RecipeEffect["RecipeEffect"]
  RecipeIngredient["RecipeIngredient"]
  RecipeKind["RecipeKind"]
  end
  subgraph Infrastructure
  CoriolisReader["CoriolisReader"]
  CoriolisSource["CoriolisSource"]
  EdEngineerBlueprintJson["EdEngineerBlueprintJson"]
  EdEngineerEffectJson["EdEngineerEffectJson"]
  EdEngineerEntryJson["EdEngineerEntryJson"]
  EdEngineerIngredientJson["EdEngineerIngredientJson"]
  EdEngineerReader["EdEngineerReader"]
  EdEngineerSource["EdEngineerSource"]
  EddiscoveryFixedSource["EddiscoveryFixedSource"]
  EliteDangerousExtractor["EliteDangerousExtractor"]
  FdevIdsCsvReader["FdevIdsCsvReader"]
  FdevIdsSource["FdevIdsSource"]
  end
  CoriolisSource -.-> IEliteDataSource
  EdEngineerSource -.-> IEliteDataSource
  EddiscoveryFixedSource -.-> IEliteDataSource
  EliteCatalogue --> EliteEngineer
  EliteCatalogue --> EliteItem
  EliteCatalogue --> EliteModule
  EliteCatalogue --> EliteOutfittingEntry
  EliteCatalogue --> EliteRecipe
  EliteDangerousExtractor --> IEliteDataSource
  EliteItem --> ItemFamily
  EliteOutfittingEntry --> OutfittingKind
  EliteRecipe --> RecipeEffect
  EliteRecipe --> RecipeIngredient
  EliteRecipe --> RecipeKind
  EliteSourceData --> EliteEngineer
  EliteSourceData --> EliteItem
  EliteSourceData --> EliteModule
  EliteSourceData --> EliteRecipe
  EliteSourceData --> EliteRecipeCodes
  FdevIdsSource -.-> IEliteDataSource
```

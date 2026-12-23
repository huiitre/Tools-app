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
  EliteRecipe["EliteRecipe"]
  EliteRecipeCodes["EliteRecipeCodes"]
  EliteSourceData["EliteSourceData"]
  IEliteDataSource(["IEliteDataSource"])
  ItemFamily["ItemFamily"]
  RecipeEffect["RecipeEffect"]
  RecipeIngredient["RecipeIngredient"]
  RecipeKind["RecipeKind"]
  end
  subgraph Infrastructure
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
  EdEngineerSource -.-> IEliteDataSource
  EddiscoveryFixedSource -.-> IEliteDataSource
  EliteCatalogue --> EliteEngineer
  EliteCatalogue --> EliteItem
  EliteCatalogue --> EliteModule
  EliteCatalogue --> EliteRecipe
  EliteDangerousExtractor --> IEliteDataSource
  EliteItem --> ItemFamily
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

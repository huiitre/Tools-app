# EliteDangerous / Extraction

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Application
  EliteCatalogue["EliteCatalogue"]
  EliteDataMerger["EliteDataMerger"]
  EliteItem["EliteItem"]
  EliteModule["EliteModule"]
  EliteRecipe["EliteRecipe"]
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
  EliteCatalogue --> EliteItem
  EliteCatalogue --> EliteModule
  EliteCatalogue --> EliteRecipe
  EliteDangerousExtractor --> IEliteDataSource
  EliteItem --> ItemFamily
  EliteRecipe --> RecipeEffect
  EliteRecipe --> RecipeIngredient
  EliteRecipe --> RecipeKind
  EliteSourceData --> EliteItem
  EliteSourceData --> EliteModule
  EliteSourceData --> EliteRecipe
  FdevIdsSource -.-> IEliteDataSource
```

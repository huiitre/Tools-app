# Palworld / Breeding

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  PalworldBreedingController["PalworldBreedingController"]
  end
  subgraph Application
  BreedingCombinationView["BreedingCombinationView"]
  BreedingCombinations["BreedingCombinations"]
  BreedingErrors["BreedingErrors"]
  BreedingExceptionDetailsView["BreedingExceptionDetailsView"]
  BreedingFormulaDetailsView["BreedingFormulaDetailsView"]
  BreedingResultView["BreedingResultView"]
  BreedingRuleView["BreedingRuleView"]
  BreedingSpeciesRefView["BreedingSpeciesRefView"]
  GetBreedingResultUseCase["GetBreedingResultUseCase"]
  IBreedingCatalogRepository(["IBreedingCatalogRepository"])
  ListBreedingAsParentUseCase["ListBreedingAsParentUseCase"]
  ListBreedingParentsUseCase["ListBreedingParentsUseCase"]
  ListBreedingRulesUseCase["ListBreedingRulesUseCase"]
  end
  subgraph Domain
  BreedingComputation["BreedingComputation"]
  BreedingEngine["BreedingEngine"]
  BreedingExceptionEntry["BreedingExceptionEntry"]
  BreedingIndexBuilder["BreedingIndexBuilder"]
  BreedingPairResult["BreedingPairResult"]
  BreedingPal["BreedingPal"]
  BreedingRule["BreedingRule"]
  BreedingRuleCodes["BreedingRuleCodes"]
  FormulaDetails["FormulaDetails"]
  Gender["Gender"]
  GenderCodes["GenderCodes"]
  end
  subgraph Infrastructure
  PostgresBreedingCatalogRepository["PostgresBreedingCatalogRepository"]
  end
  BreedingCombinationView --> BreedingPairResult
  BreedingCombinationView --> BreedingPal
  BreedingCombinationView --> BreedingRuleCodes
  BreedingCombinationView --> FormulaDetails
  BreedingCombinationView --> GenderCodes
  BreedingCombinations --> BreedingIndexBuilder
  BreedingCombinations --> BreedingPairResult
  BreedingComputation --> BreedingRule
  BreedingComputation --> FormulaDetails
  BreedingEngine --> BreedingComputation
  BreedingEngine --> BreedingExceptionEntry
  BreedingEngine --> BreedingPal
  BreedingEngine --> FormulaDetails
  BreedingErrors --> GenderCodes
  BreedingFormulaDetailsView --> FormulaDetails
  BreedingIndexBuilder --> BreedingEngine
  BreedingIndexBuilder --> BreedingExceptionEntry
  BreedingIndexBuilder --> BreedingPairResult
  BreedingIndexBuilder --> BreedingPal
  BreedingIndexBuilder --> FormulaDetails
  BreedingPairResult --> BreedingRule
  BreedingPairResult --> FormulaDetails
  BreedingResultView --> BreedingComputation
  BreedingResultView --> BreedingPal
  BreedingResultView --> BreedingRuleCodes
  BreedingResultView --> FormulaDetails
  BreedingResultView --> GenderCodes
  BreedingSpeciesRefView --> BreedingPal
  GetBreedingResultUseCase --> IBreedingCatalogRepository
  GetBreedingResultUseCase --> BreedingEngine
  IBreedingCatalogRepository --> BreedingExceptionEntry
  IBreedingCatalogRepository --> BreedingPal
  ListBreedingAsParentUseCase --> IBreedingCatalogRepository
  ListBreedingParentsUseCase --> IBreedingCatalogRepository
  ListBreedingRulesUseCase --> IBreedingCatalogRepository
  ListBreedingRulesUseCase --> GenderCodes
  PalworldBreedingController --> GetBreedingResultUseCase
  PalworldBreedingController --> ListBreedingAsParentUseCase
  PalworldBreedingController --> ListBreedingParentsUseCase
  PalworldBreedingController --> ListBreedingRulesUseCase
  PostgresBreedingCatalogRepository -.-> IBreedingCatalogRepository
  PostgresBreedingCatalogRepository --> BreedingExceptionEntry
  PostgresBreedingCatalogRepository --> BreedingPal
  PostgresBreedingCatalogRepository --> GenderCodes
```

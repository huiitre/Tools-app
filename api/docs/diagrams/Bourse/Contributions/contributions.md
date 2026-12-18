# Bourse / Contributions

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  BourseContributionsController["BourseContributionsController"]
  end
  subgraph Application
  IMonthlyContributionRepository(["IMonthlyContributionRepository"])
  ListMyMonthlyContributionsUseCase["ListMyMonthlyContributionsUseCase"]
  MonthlyContributionCipher["MonthlyContributionCipher"]
  MonthlyContributionView["MonthlyContributionView"]
  SaveMyMonthlyContributionsUseCase["SaveMyMonthlyContributionsUseCase"]
  StoredMonthlyContribution["StoredMonthlyContribution"]
  end
  subgraph Domain
  MonthlyContribution["MonthlyContribution"]
  end
  subgraph Infrastructure
  PostgresMonthlyContributionRepository["PostgresMonthlyContributionRepository"]
  end
  BourseContributionsController --> ListMyMonthlyContributionsUseCase
  BourseContributionsController --> SaveMyMonthlyContributionsUseCase
  BourseContributionsController --> MonthlyContribution
  ListMyMonthlyContributionsUseCase --> IMonthlyContributionRepository
  ListMyMonthlyContributionsUseCase --> MonthlyContributionCipher
  MonthlyContributionCipher --> MonthlyContribution
  PostgresMonthlyContributionRepository -.-> IMonthlyContributionRepository
  SaveMyMonthlyContributionsUseCase --> IMonthlyContributionRepository
  SaveMyMonthlyContributionsUseCase --> MonthlyContributionCipher
  SaveMyMonthlyContributionsUseCase --> MonthlyContribution
```

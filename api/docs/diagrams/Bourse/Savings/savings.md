# Bourse / Savings

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  BourseSavingsController["BourseSavingsController"]
  end
  subgraph Application
  ISavingsRepository(["ISavingsRepository"])
  ListSavingsProductsUseCase["ListSavingsProductsUseCase"]
  SavingsProductView["SavingsProductView"]
  SavingsRateView["SavingsRateView"]
  SetSavingsRateCommand["SetSavingsRateCommand"]
  SetSavingsRateUseCase["SetSavingsRateUseCase"]
  end
  subgraph Domain
  SavingsProduct["SavingsProduct"]
  SavingsRate["SavingsRate"]
  SavingsSimulator["SavingsSimulator"]
  end
  subgraph Infrastructure
  PostgresSavingsRepository["PostgresSavingsRepository"]
  end
  BourseSavingsController --> ListSavingsProductsUseCase
  BourseSavingsController --> SetSavingsRateUseCase
  ISavingsRepository --> SavingsProduct
  ISavingsRepository --> SavingsRate
  ListSavingsProductsUseCase --> ISavingsRepository
  PostgresSavingsRepository -.-> ISavingsRepository
  PostgresSavingsRepository --> SavingsProduct
  PostgresSavingsRepository --> SavingsRate
  SavingsProduct --> SavingsRate
  SavingsProductView --> SavingsProduct
  SavingsSimulator --> SavingsProduct
  SetSavingsRateUseCase --> ISavingsRepository
  SetSavingsRateUseCase --> SavingsRate
```

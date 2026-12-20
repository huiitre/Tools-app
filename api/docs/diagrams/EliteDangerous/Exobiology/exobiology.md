# EliteDangerous / Exobiology

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  CommanderRequest["CommanderRequest"]
  ExobioBatchRequest["ExobioBatchRequest"]
  ExobioDeathRequest["ExobioDeathRequest"]
  ExobioSaleRequest["ExobioSaleRequest"]
  ExobioSampleRequest["ExobioSampleRequest"]
  ExobiologyController["ExobiologyController"]
  RecordedResponse["RecordedResponse"]
  end
  subgraph Application
  ExobioBatch["ExobioBatch"]
  ExobioDeathView["ExobioDeathView"]
  ExobioHistoryView["ExobioHistoryView"]
  ExobioSaleView["ExobioSaleView"]
  ExobioSampleView["ExobioSampleView"]
  GetExobioHistoryUseCase["GetExobioHistoryUseCase"]
  IExobioHistoryRepository(["IExobioHistoryRepository"])
  RecordDeathsUseCase["RecordDeathsUseCase"]
  RecordSalesUseCase["RecordSalesUseCase"]
  RecordSamplesUseCase["RecordSamplesUseCase"]
  end
  subgraph Domain
  Commander["Commander"]
  ExobioDeath["ExobioDeath"]
  ExobioSale["ExobioSale"]
  ExobioSample["ExobioSample"]
  OrganicSpecies["OrganicSpecies"]
  end
  subgraph Infrastructure
  PostgresExobioHistoryRepository["PostgresExobioHistoryRepository"]
  end
  CommanderRequest --> Commander
  ExobioBatchRequest --> Commander
  ExobioSale --> OrganicSpecies
  ExobioSaleRequest --> OrganicSpecies
  ExobioSample --> OrganicSpecies
  ExobioSampleRequest --> OrganicSpecies
  ExobiologyController --> GetExobioHistoryUseCase
  ExobiologyController --> RecordDeathsUseCase
  ExobiologyController --> RecordSalesUseCase
  ExobiologyController --> RecordSamplesUseCase
  ExobiologyController --> Commander
  ExobiologyController --> ExobioDeath
  ExobiologyController --> ExobioSale
  ExobiologyController --> ExobioSample
  GetExobioHistoryUseCase --> IExobioHistoryRepository
  IExobioHistoryRepository --> Commander
  IExobioHistoryRepository --> ExobioDeath
  IExobioHistoryRepository --> ExobioSale
  IExobioHistoryRepository --> ExobioSample
  PostgresExobioHistoryRepository -.-> IExobioHistoryRepository
  PostgresExobioHistoryRepository --> Commander
  PostgresExobioHistoryRepository --> ExobioDeath
  PostgresExobioHistoryRepository --> ExobioSale
  PostgresExobioHistoryRepository --> ExobioSample
  RecordDeathsUseCase --> IExobioHistoryRepository
  RecordDeathsUseCase --> Commander
  RecordDeathsUseCase --> ExobioDeath
  RecordSalesUseCase --> IExobioHistoryRepository
  RecordSalesUseCase --> Commander
  RecordSalesUseCase --> ExobioSale
  RecordSamplesUseCase --> IExobioHistoryRepository
  RecordSamplesUseCase --> Commander
  RecordSamplesUseCase --> ExobioSample
```

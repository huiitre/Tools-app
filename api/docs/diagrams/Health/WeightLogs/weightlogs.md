# Health / WeightLogs

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  WeightLogController["WeightLogController"]
  end
  subgraph Application
  CreateWeightLogCommand["CreateWeightLogCommand"]
  CreateWeightLogUseCase["CreateWeightLogUseCase"]
  DeleteWeightLogUseCase["DeleteWeightLogUseCase"]
  IWeightLogRepository(["IWeightLogRepository"])
  ListMyWeightLogsUseCase["ListMyWeightLogsUseCase"]
  UpdateWeightLogCommand["UpdateWeightLogCommand"]
  UpdateWeightLogUseCase["UpdateWeightLogUseCase"]
  WeightLogErrors["WeightLogErrors"]
  WeightLogView["WeightLogView"]
  end
  subgraph Domain
  WeightLog["WeightLog"]
  end
  subgraph Infrastructure
  PostgresWeightLogRepository["PostgresWeightLogRepository"]
  end
  CreateWeightLogUseCase --> IWeightLogRepository
  CreateWeightLogUseCase --> WeightLog
  DeleteWeightLogUseCase --> IWeightLogRepository
  IWeightLogRepository --> WeightLog
  ListMyWeightLogsUseCase --> IWeightLogRepository
  PostgresWeightLogRepository -.-> IWeightLogRepository
  PostgresWeightLogRepository --> WeightLog
  UpdateWeightLogUseCase --> IWeightLogRepository
  WeightLogController --> CreateWeightLogUseCase
  WeightLogController --> DeleteWeightLogUseCase
  WeightLogController --> ListMyWeightLogsUseCase
  WeightLogController --> UpdateWeightLogUseCase
  WeightLogView --> WeightLog
```

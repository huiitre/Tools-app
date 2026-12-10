# Dofus / Jobs

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  DofusJobsController["DofusJobsController"]
  end
  subgraph Application
  IJobRepository(["IJobRepository"])
  JobView["JobView"]
  ListJobsUseCase["ListJobsUseCase"]
  end
  subgraph Infrastructure
  PostgresJobRepository["PostgresJobRepository"]
  end
  DofusJobsController --> ListJobsUseCase
  ListJobsUseCase --> IJobRepository
  PostgresJobRepository -.-> IJobRepository
```

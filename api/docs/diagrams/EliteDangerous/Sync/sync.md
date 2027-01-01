# EliteDangerous / Sync

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  EliteReferenceSyncController["EliteReferenceSyncController"]
  end
  subgraph Application
  EliteReferenceSyncReport["EliteReferenceSyncReport"]
  EliteReferenceSynchronizer["EliteReferenceSynchronizer"]
  EliteSyncCount["EliteSyncCount"]
  EliteUpsertOutcome["EliteUpsertOutcome"]
  IEliteReferenceRepository(["IEliteReferenceRepository"])
  IEliteReferenceSource(["IEliteReferenceSource"])
  ModuleTextKeys["ModuleTextKeys"]
  SyncEliteReferenceDataUseCase["SyncEliteReferenceDataUseCase"]
  end
  subgraph Infrastructure
  EliteAssetsReferenceSource["EliteAssetsReferenceSource"]
  EliteExtractorSync["EliteExtractorSync"]
  PostgresEliteReferenceRepository["PostgresEliteReferenceRepository"]
  end
  EliteAssetsReferenceSource -.-> IEliteReferenceSource
  EliteExtractorSync --> EliteReferenceSynchronizer
  EliteReferenceSyncController --> SyncEliteReferenceDataUseCase
  EliteReferenceSyncReport --> EliteSyncCount
  EliteReferenceSynchronizer --> IEliteReferenceRepository
  EliteReferenceSynchronizer --> IEliteReferenceSource
  PostgresEliteReferenceRepository -.-> IEliteReferenceRepository
  SyncEliteReferenceDataUseCase --> EliteReferenceSynchronizer
```

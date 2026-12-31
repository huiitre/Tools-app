# EliteDangerous / Conflicts

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Application
  ConflictRecorder["ConflictRecorder"]
  ISystemConflictRepository(["ISystemConflictRepository"])
  end
  subgraph Domain
  FactionConflict["FactionConflict"]
  SystemConflicts["SystemConflicts"]
  end
  subgraph Infrastructure
  EddnConflictHandler["EddnConflictHandler"]
  PostgresSystemConflictRepository["PostgresSystemConflictRepository"]
  end
  ConflictRecorder --> ISystemConflictRepository
  ConflictRecorder --> SystemConflicts
  EddnConflictHandler --> ConflictRecorder
  EddnConflictHandler --> FactionConflict
  EddnConflictHandler --> SystemConflicts
  ISystemConflictRepository --> SystemConflicts
  PostgresSystemConflictRepository -.-> ISystemConflictRepository
  PostgresSystemConflictRepository --> SystemConflicts
  SystemConflicts --> FactionConflict
```

# Palworld / ServerData

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  PalworldServerDataController["PalworldServerDataController"]
  end
  subgraph Application
  BaseSnapshotData["BaseSnapshotData"]
  BaseSummaryView["BaseSummaryView"]
  GetServerInventoryUseCase["GetServerInventoryUseCase"]
  GuildSnapshotData["GuildSnapshotData"]
  GuildSummaryView["GuildSummaryView"]
  IGuildQueryRepository(["IGuildQueryRepository"])
  IPalInstanceQueryRepository(["IPalInstanceQueryRepository"])
  IServerDataRepository(["IServerDataRepository"])
  IServerInventoryQueryRepository(["IServerInventoryQueryRepository"])
  IServerSnapshotSource(["IServerSnapshotSource"])
  ImportServerSnapshotsUseCase["ImportServerSnapshotsUseCase"]
  ListBasePalsUseCase["ListBasePalsUseCase"]
  ListGuildsUseCase["ListGuildsUseCase"]
  ListPalInstanceHistoryUseCase["ListPalInstanceHistoryUseCase"]
  PalInstanceSnapshotData["PalInstanceSnapshotData"]
  PalInstanceSnapshotView["PalInstanceSnapshotView"]
  PalInstanceSummaryView["PalInstanceSummaryView"]
  PendingSnapshotFile["PendingSnapshotFile"]
  PlayerSnapshotData["PlayerSnapshotData"]
  PlayerSummaryView["PlayerSummaryView"]
  ServerDataInventoryView["ServerDataInventoryView"]
  ServerDataSyncReport["ServerDataSyncReport"]
  ServerPalInventoryView["ServerPalInventoryView"]
  ServerSnapshotData["ServerSnapshotData"]
  ServerSnapshotImporter["ServerSnapshotImporter"]
  end
  subgraph Infrastructure
  PalworldServerDataSchedulerService["PalworldServerDataSchedulerService"]
  PostgresServerDataQueryRepository["PostgresServerDataQueryRepository"]
  PostgresServerDataRepository["PostgresServerDataRepository"]
  ServerSnapshotFileSource["ServerSnapshotFileSource"]
  end
  GetServerInventoryUseCase --> IGuildQueryRepository
  GetServerInventoryUseCase --> IServerInventoryQueryRepository
  ImportServerSnapshotsUseCase --> ServerSnapshotImporter
  ListBasePalsUseCase --> IPalInstanceQueryRepository
  ListGuildsUseCase --> IGuildQueryRepository
  ListPalInstanceHistoryUseCase --> IPalInstanceQueryRepository
  PalworldServerDataController --> GetServerInventoryUseCase
  PalworldServerDataController --> ImportServerSnapshotsUseCase
  PalworldServerDataController --> ListBasePalsUseCase
  PalworldServerDataController --> ListGuildsUseCase
  PalworldServerDataController --> ListPalInstanceHistoryUseCase
  PostgresServerDataQueryRepository -.-> IGuildQueryRepository
  PostgresServerDataQueryRepository -.-> IPalInstanceQueryRepository
  PostgresServerDataQueryRepository -.-> IServerInventoryQueryRepository
  PostgresServerDataRepository -.-> IServerDataRepository
  ServerSnapshotFileSource -.-> IServerSnapshotSource
  ServerSnapshotImporter --> IServerDataRepository
  ServerSnapshotImporter --> IServerSnapshotSource
```

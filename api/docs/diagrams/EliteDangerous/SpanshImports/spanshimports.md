# EliteDangerous / SpanshImports

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  SpanshImportsController["SpanshImportsController"]
  StartSpanshImportRequest["StartSpanshImportRequest"]
  end
  subgraph Application
  CancelSpanshImportUseCase["CancelSpanshImportUseCase"]
  GetLatestSpanshImportUseCase["GetLatestSpanshImportUseCase"]
  IPopulatedGalaxy(["IPopulatedGalaxy"])
  IPopulatedGalaxySource(["IPopulatedGalaxySource"])
  ISpanshImportRepository(["ISpanshImportRepository"])
  SpanshImportRunner["SpanshImportRunner"]
  SpanshImportTopic["SpanshImportTopic"]
  SpanshImportView["SpanshImportView"]
  StartSpanshImportUseCase["StartSpanshImportUseCase"]
  SystemImportResult["SystemImportResult"]
  SystemImporter["SystemImporter"]
  end
  subgraph Domain
  PopulatedSystem["PopulatedSystem"]
  SpanshImport["SpanshImport"]
  SpanshImportStatus["SpanshImportStatus"]
  end
  subgraph Infrastructure
  CountingStream["CountingStream"]
  PostgresSpanshImportRepository["PostgresSpanshImportRepository"]
  SpanshBody["SpanshBody"]
  SpanshCommodity["SpanshCommodity"]
  SpanshCoordinates["SpanshCoordinates"]
  SpanshMarket["SpanshMarket"]
  SpanshPads["SpanshPads"]
  SpanshPopulatedGalaxySource["SpanshPopulatedGalaxySource"]
  SpanshRival["SpanshRival"]
  SpanshStation["SpanshStation"]
  SpanshSystem["SpanshSystem"]
  SpanshSystemReader["SpanshSystemReader"]
  SpanshTimestamps["SpanshTimestamps"]
  end
  CancelSpanshImportUseCase --> SpanshImportRunner
  GetLatestSpanshImportUseCase --> ISpanshImportRepository
  GetLatestSpanshImportUseCase --> SpanshImportRunner
  IPopulatedGalaxy --> PopulatedSystem
  ISpanshImportRepository --> SpanshImport
  PostgresSpanshImportRepository -.-> ISpanshImportRepository
  PostgresSpanshImportRepository --> SpanshImport
  SpanshImport --> SpanshImportStatus
  SpanshImportRunner --> SpanshImport
  SpanshImportView --> SpanshImport
  SpanshImportsController --> CancelSpanshImportUseCase
  SpanshImportsController --> GetLatestSpanshImportUseCase
  SpanshImportsController --> StartSpanshImportUseCase
  SpanshPopulatedGalaxySource -.-> IPopulatedGalaxySource
  SpanshPopulatedGalaxySource --> PopulatedSystem
  SpanshSystem --> SpanshCoordinates
  SpanshSystemReader --> PopulatedSystem
  StartSpanshImportUseCase --> SpanshImportRunner
  SystemImporter --> PopulatedSystem
```

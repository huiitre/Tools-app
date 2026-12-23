# Core / Extractors

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  InternalExtractorsController["InternalExtractorsController"]
  end
  subgraph Application
  ExtractedFile["ExtractedFile"]
  Extraction["Extraction"]
  ExtractionOutcome["ExtractionOutcome"]
  ExtractionReport["ExtractionReport"]
  ExtractionRunner["ExtractionRunner"]
  ExtractorsOptions["ExtractorsOptions"]
  IExtractorOutputStore(["IExtractorOutputStore"])
  IExtractorSync(["IExtractorSync"])
  IGameExtractor(["IGameExtractor"])
  RunExtractorUseCase["RunExtractorUseCase"]
  SourceFiles["SourceFiles"]
  SyncResult["SyncResult"]
  end
  subgraph Domain
  ExtractorCode["ExtractorCode"]
  ExtractorCodes["ExtractorCodes"]
  ExtractorManifest["ExtractorManifest"]
  OutputFile["OutputFile"]
  SourceVersion["SourceVersion"]
  end
  subgraph Infrastructure
  ExtractorSchedulerService["ExtractorSchedulerService"]
  FileSystemExtractorOutputStore["FileSystemExtractorOutputStore"]
  end
  subgraph Autre
  ExtractorsModule["ExtractorsModule"]
  end
  Extraction --> ExtractedFile
  Extraction --> SourceFiles
  ExtractionReport --> ExtractionOutcome
  ExtractionReport --> OutputFile
  ExtractionRunner --> ExtractorsOptions
  ExtractionRunner --> IExtractorOutputStore
  ExtractionRunner --> IExtractorSync
  ExtractionRunner --> IGameExtractor
  ExtractionRunner --> ExtractorManifest
  ExtractionRunner --> OutputFile
  ExtractorManifest --> OutputFile
  ExtractorManifest --> SourceVersion
  ExtractorSchedulerService --> ExtractorsOptions
  FileSystemExtractorOutputStore --> ExtractorsOptions
  FileSystemExtractorOutputStore -.-> IExtractorOutputStore
  FileSystemExtractorOutputStore --> ExtractorManifest
  IExtractorOutputStore --> ExtractorManifest
  IGameExtractor --> SourceVersion
  InternalExtractorsController --> RunExtractorUseCase
  RunExtractorUseCase --> ExtractionRunner
  RunExtractorUseCase --> ExtractorCodes
  SourceFiles --> ExtractedFile
```

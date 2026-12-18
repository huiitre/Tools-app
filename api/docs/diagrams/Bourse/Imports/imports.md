# Bourse / Imports

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  BourseImportsController["BourseImportsController"]
  end
  subgraph Application
  AnalyzedLine["AnalyzedLine"]
  AnalyzedStatement["AnalyzedStatement"]
  BrokerStatementReaders["BrokerStatementReaders"]
  BrokerView["BrokerView"]
  IBrokerStatementReader(["IBrokerStatementReader"])
  IImportRepository(["IImportRepository"])
  ILabelMappingRepository(["ILabelMappingRepository"])
  ImportPreviewView["ImportPreviewView"]
  ImportRecord["ImportRecord"]
  ImportStatementUseCase["ImportStatementUseCase"]
  ImportView["ImportView"]
  ListAccountImportsUseCase["ListAccountImportsUseCase"]
  ListBrokersUseCase["ListBrokersUseCase"]
  MapStatementLabelCommand["MapStatementLabelCommand"]
  MapStatementLabelUseCase["MapStatementLabelUseCase"]
  PreviewImportUseCase["PreviewImportUseCase"]
  StatementAnalyzer["StatementAnalyzer"]
  StatementLabelView["StatementLabelView"]
  end
  subgraph Domain
  StatementLine["StatementLine"]
  StatementLines["StatementLines"]
  end
  subgraph Infrastructure
  FortuneoStatementReader["FortuneoStatementReader"]
  PostgresImportRepository["PostgresImportRepository"]
  PostgresLabelMappingRepository["PostgresLabelMappingRepository"]
  end
  AnalyzedLine --> StatementLine
  AnalyzedStatement --> AnalyzedLine
  BourseImportsController --> ImportStatementUseCase
  BourseImportsController --> ListAccountImportsUseCase
  BourseImportsController --> ListBrokersUseCase
  BourseImportsController --> MapStatementLabelUseCase
  BourseImportsController --> PreviewImportUseCase
  BrokerStatementReaders --> IBrokerStatementReader
  FortuneoStatementReader -.-> IBrokerStatementReader
  FortuneoStatementReader --> StatementLine
  IBrokerStatementReader --> StatementLine
  ImportStatementUseCase --> IImportRepository
  ImportStatementUseCase --> StatementAnalyzer
  ListAccountImportsUseCase --> IImportRepository
  ListBrokersUseCase --> BrokerStatementReaders
  MapStatementLabelUseCase --> BrokerStatementReaders
  MapStatementLabelUseCase --> ILabelMappingRepository
  PostgresImportRepository -.-> IImportRepository
  PostgresLabelMappingRepository -.-> ILabelMappingRepository
  PreviewImportUseCase --> StatementAnalyzer
  StatementAnalyzer --> BrokerStatementReaders
  StatementAnalyzer --> ILabelMappingRepository
  StatementAnalyzer --> StatementLines
  StatementLines --> StatementLine
```

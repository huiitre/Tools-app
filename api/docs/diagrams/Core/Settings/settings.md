# Core / Settings

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  ModuleSettingsController["ModuleSettingsController"]
  UpdateModuleSettingsRequest["UpdateModuleSettingsRequest"]
  end
  subgraph Application
  GetModuleSettingsUseCase["GetModuleSettingsUseCase"]
  ISettingValueRepository(["ISettingValueRepository"])
  ModuleSettingView["ModuleSettingView"]
  SettingReader["SettingReader"]
  UpdateModuleSettingsUseCase["UpdateModuleSettingsUseCase"]
  end
  subgraph Domain
  BooleanSetting["BooleanSetting"]
  ChoiceSetting["ChoiceSetting"]
  DecimalSetting["DecimalSetting"]
  EditableSetting["EditableSetting"]
  IntegerSetting["IntegerSetting"]
  MultiChoiceSetting["MultiChoiceSetting"]
  ResolvedSetting["ResolvedSetting"]
  SettingAudience["SettingAudience"]
  SettingCatalog["SettingCatalog"]
  SettingDefinition["SettingDefinition"]
  SettingResolution["SettingResolution"]
  SettingScope["SettingScope"]
  SettingScopes["SettingScopes"]
  SettingValue["SettingValue"]
  TextSetting["TextSetting"]
  end
  subgraph Infrastructure
  PostgresSettingValueRepository["PostgresSettingValueRepository"]
  end
  subgraph Autre
  SettingsModule["SettingsModule"]
  end
  BooleanSetting -.-> SettingDefinition
  ChoiceSetting -.-> SettingDefinition
  DecimalSetting -.-> SettingDefinition
  EditableSetting --> SettingDefinition
  EditableSetting --> SettingScope
  EditableSetting --> SettingAudience
  EditableSetting --> SettingResolution
  EditableSetting --> SettingValue
  GetModuleSettingsUseCase --> SettingReader
  ISettingValueRepository --> SettingDefinition
  ISettingValueRepository --> SettingResolution
  ISettingValueRepository --> SettingValue
  IntegerSetting -.-> SettingDefinition
  ModuleSettingsController --> GetModuleSettingsUseCase
  ModuleSettingsController --> UpdateModuleSettingsUseCase
  MultiChoiceSetting -.-> SettingDefinition
  PostgresSettingValueRepository -.-> ISettingValueRepository
  PostgresSettingValueRepository --> SettingValue
  ResolvedSetting --> SettingDefinition
  SettingAudience --> SettingDefinition
  SettingCatalog --> BooleanSetting
  SettingCatalog --> ChoiceSetting
  SettingCatalog --> IntegerSetting
  SettingCatalog --> SettingDefinition
  SettingCatalog --> SettingScopes
  SettingDefinition --> SettingCatalog
  SettingReader --> ISettingValueRepository
  SettingReader --> EditableSetting
  SettingReader --> ResolvedSetting
  SettingReader --> SettingAudience
  SettingReader --> SettingCatalog
  SettingReader --> SettingDefinition
  SettingReader --> SettingResolution
  SettingReader --> SettingValue
  SettingResolution --> ResolvedSetting
  SettingResolution --> SettingAudience
  SettingResolution --> SettingDefinition
  SettingResolution --> SettingValue
  SettingValue --> SettingScope
  SettingsModule --> SettingCatalog
  TextSetting -.-> SettingDefinition
  UpdateModuleSettingsUseCase --> ISettingValueRepository
  UpdateModuleSettingsUseCase --> SettingReader
```

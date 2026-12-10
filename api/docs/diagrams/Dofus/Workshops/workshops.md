# Dofus / Workshops

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  DofusWorkshopTagsController["DofusWorkshopTagsController"]
  DofusWorkshopsController["DofusWorkshopsController"]
  end
  subgraph Application
  AddTagsToWorkshopUseCase["AddTagsToWorkshopUseCase"]
  CreateWorkshopCommand["CreateWorkshopCommand"]
  CreateWorkshopTagCommand["CreateWorkshopTagCommand"]
  CreateWorkshopTagUseCase["CreateWorkshopTagUseCase"]
  CreateWorkshopUseCase["CreateWorkshopUseCase"]
  DeleteWorkshopTagUseCase["DeleteWorkshopTagUseCase"]
  DeleteWorkshopUseCase["DeleteWorkshopUseCase"]
  GetWorkshopDetailUseCase["GetWorkshopDetailUseCase"]
  IWorkshopReader(["IWorkshopReader"])
  IWorkshopRepository(["IWorkshopRepository"])
  IWorkshopTagRepository(["IWorkshopTagRepository"])
  ListWorkshopTagsUseCase["ListWorkshopTagsUseCase"]
  ListWorkshopsUseCase["ListWorkshopsUseCase"]
  RemoveTagFromWorkshopUseCase["RemoveTagFromWorkshopUseCase"]
  UpdateWorkshopCommand["UpdateWorkshopCommand"]
  UpdateWorkshopTagCommand["UpdateWorkshopTagCommand"]
  UpdateWorkshopTagUseCase["UpdateWorkshopTagUseCase"]
  UpdateWorkshopUseCase["UpdateWorkshopUseCase"]
  WorkshopDetailView["WorkshopDetailView"]
  WorkshopErrors["WorkshopErrors"]
  WorkshopIngredientView["WorkshopIngredientView"]
  WorkshopItemView["WorkshopItemView"]
  WorkshopLinkView["WorkshopLinkView"]
  WorkshopTagView["WorkshopTagView"]
  WorkshopView["WorkshopView"]
  end
  subgraph Domain
  Workshop["Workshop"]
  WorkshopIngredientNode["WorkshopIngredientNode"]
  WorkshopQuantities["WorkshopQuantities"]
  WorkshopTag["WorkshopTag"]
  end
  subgraph Infrastructure
  PostgresWorkshopReader["PostgresWorkshopReader"]
  PostgresWorkshopRepository["PostgresWorkshopRepository"]
  PostgresWorkshopTagRepository["PostgresWorkshopTagRepository"]
  end
  AddTagsToWorkshopUseCase --> IWorkshopRepository
  CreateWorkshopTagUseCase --> IWorkshopTagRepository
  CreateWorkshopTagUseCase --> WorkshopTag
  CreateWorkshopUseCase --> IWorkshopRepository
  CreateWorkshopUseCase --> Workshop
  DeleteWorkshopTagUseCase --> IWorkshopTagRepository
  DeleteWorkshopUseCase --> IWorkshopRepository
  DofusWorkshopTagsController --> CreateWorkshopTagUseCase
  DofusWorkshopTagsController --> DeleteWorkshopTagUseCase
  DofusWorkshopTagsController --> ListWorkshopTagsUseCase
  DofusWorkshopTagsController --> UpdateWorkshopTagUseCase
  DofusWorkshopsController --> AddTagsToWorkshopUseCase
  DofusWorkshopsController --> CreateWorkshopUseCase
  DofusWorkshopsController --> DeleteWorkshopUseCase
  DofusWorkshopsController --> GetWorkshopDetailUseCase
  DofusWorkshopsController --> ListWorkshopsUseCase
  DofusWorkshopsController --> RemoveTagFromWorkshopUseCase
  DofusWorkshopsController --> UpdateWorkshopUseCase
  GetWorkshopDetailUseCase --> IWorkshopReader
  IWorkshopRepository --> Workshop
  IWorkshopTagRepository --> WorkshopTag
  ListWorkshopTagsUseCase --> IWorkshopTagRepository
  ListWorkshopsUseCase --> IWorkshopReader
  PostgresWorkshopReader -.-> IWorkshopReader
  PostgresWorkshopReader --> WorkshopIngredientNode
  PostgresWorkshopReader --> WorkshopQuantities
  PostgresWorkshopRepository -.-> IWorkshopRepository
  PostgresWorkshopRepository --> Workshop
  PostgresWorkshopTagRepository -.-> IWorkshopTagRepository
  PostgresWorkshopTagRepository --> WorkshopTag
  RemoveTagFromWorkshopUseCase --> IWorkshopRepository
  UpdateWorkshopTagUseCase --> IWorkshopTagRepository
  UpdateWorkshopUseCase --> IWorkshopReader
  UpdateWorkshopUseCase --> IWorkshopRepository
  WorkshopQuantities --> WorkshopIngredientNode
```

# Dofus / Workshops

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  DofusWorkshopTagsController["DofusWorkshopTagsController"]
  DofusWorkshopsController["DofusWorkshopsController"]
  end
  subgraph Application
  AddItemsToWorkshopUseCase["AddItemsToWorkshopUseCase"]
  AddTagsToWorkshopUseCase["AddTagsToWorkshopUseCase"]
  CraftIngredientUseCase["CraftIngredientUseCase"]
  CreateWorkshopCommand["CreateWorkshopCommand"]
  CreateWorkshopTagCommand["CreateWorkshopTagCommand"]
  CreateWorkshopTagUseCase["CreateWorkshopTagUseCase"]
  CreateWorkshopUseCase["CreateWorkshopUseCase"]
  DeleteWorkshopItemUseCase["DeleteWorkshopItemUseCase"]
  DeleteWorkshopTagUseCase["DeleteWorkshopTagUseCase"]
  DeleteWorkshopUseCase["DeleteWorkshopUseCase"]
  GetWorkshopDetailUseCase["GetWorkshopDetailUseCase"]
  IWorkshopItemRepository(["IWorkshopItemRepository"])
  IWorkshopReader(["IWorkshopReader"])
  IWorkshopRepository(["IWorkshopRepository"])
  IWorkshopTagRepository(["IWorkshopTagRepository"])
  ListWorkshopTagsUseCase["ListWorkshopTagsUseCase"]
  ListWorkshopsUseCase["ListWorkshopsUseCase"]
  RemoveTagFromWorkshopUseCase["RemoveTagFromWorkshopUseCase"]
  SearchCraftableItemsUseCase["SearchCraftableItemsUseCase"]
  UncraftIngredientUseCase["UncraftIngredientUseCase"]
  UpdateIngredientQuantityObtainedUseCase["UpdateIngredientQuantityObtainedUseCase"]
  UpdateWorkshopCommand["UpdateWorkshopCommand"]
  UpdateWorkshopItemQuantityUseCase["UpdateWorkshopItemQuantityUseCase"]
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
  WorkshopItemContent["WorkshopItemContent"]
  WorkshopQuantities["WorkshopQuantities"]
  WorkshopTag["WorkshopTag"]
  end
  subgraph Infrastructure
  PostgresWorkshopItemRepository["PostgresWorkshopItemRepository"]
  PostgresWorkshopReader["PostgresWorkshopReader"]
  PostgresWorkshopRepository["PostgresWorkshopRepository"]
  PostgresWorkshopTagRepository["PostgresWorkshopTagRepository"]
  end
  AddItemsToWorkshopUseCase --> IWorkshopItemRepository
  AddItemsToWorkshopUseCase --> IWorkshopReader
  AddItemsToWorkshopUseCase --> IWorkshopRepository
  AddTagsToWorkshopUseCase --> IWorkshopRepository
  CraftIngredientUseCase --> IWorkshopItemRepository
  CraftIngredientUseCase --> IWorkshopReader
  CraftIngredientUseCase --> IWorkshopRepository
  CreateWorkshopTagUseCase --> IWorkshopTagRepository
  CreateWorkshopTagUseCase --> WorkshopTag
  CreateWorkshopUseCase --> IWorkshopRepository
  CreateWorkshopUseCase --> Workshop
  DeleteWorkshopItemUseCase --> IWorkshopItemRepository
  DeleteWorkshopItemUseCase --> IWorkshopRepository
  DeleteWorkshopTagUseCase --> IWorkshopTagRepository
  DeleteWorkshopUseCase --> IWorkshopRepository
  DofusWorkshopTagsController --> CreateWorkshopTagUseCase
  DofusWorkshopTagsController --> DeleteWorkshopTagUseCase
  DofusWorkshopTagsController --> ListWorkshopTagsUseCase
  DofusWorkshopTagsController --> UpdateWorkshopTagUseCase
  DofusWorkshopsController --> AddItemsToWorkshopUseCase
  DofusWorkshopsController --> AddTagsToWorkshopUseCase
  DofusWorkshopsController --> CraftIngredientUseCase
  DofusWorkshopsController --> CreateWorkshopUseCase
  DofusWorkshopsController --> DeleteWorkshopItemUseCase
  DofusWorkshopsController --> DeleteWorkshopUseCase
  DofusWorkshopsController --> GetWorkshopDetailUseCase
  DofusWorkshopsController --> ListWorkshopsUseCase
  DofusWorkshopsController --> RemoveTagFromWorkshopUseCase
  DofusWorkshopsController --> SearchCraftableItemsUseCase
  DofusWorkshopsController --> UncraftIngredientUseCase
  DofusWorkshopsController --> UpdateIngredientQuantityObtainedUseCase
  DofusWorkshopsController --> UpdateWorkshopItemQuantityUseCase
  DofusWorkshopsController --> UpdateWorkshopUseCase
  GetWorkshopDetailUseCase --> IWorkshopReader
  IWorkshopItemRepository --> WorkshopItemContent
  IWorkshopRepository --> Workshop
  IWorkshopTagRepository --> WorkshopTag
  ListWorkshopTagsUseCase --> IWorkshopTagRepository
  ListWorkshopsUseCase --> IWorkshopReader
  PostgresWorkshopItemRepository -.-> IWorkshopItemRepository
  PostgresWorkshopItemRepository --> WorkshopIngredientNode
  PostgresWorkshopItemRepository --> WorkshopItemContent
  PostgresWorkshopReader -.-> IWorkshopReader
  PostgresWorkshopReader --> WorkshopIngredientNode
  PostgresWorkshopReader --> WorkshopQuantities
  PostgresWorkshopRepository -.-> IWorkshopRepository
  PostgresWorkshopRepository --> Workshop
  PostgresWorkshopTagRepository -.-> IWorkshopTagRepository
  PostgresWorkshopTagRepository --> WorkshopTag
  RemoveTagFromWorkshopUseCase --> IWorkshopRepository
  SearchCraftableItemsUseCase --> IWorkshopReader
  UncraftIngredientUseCase --> IWorkshopItemRepository
  UncraftIngredientUseCase --> IWorkshopRepository
  UpdateIngredientQuantityObtainedUseCase --> IWorkshopItemRepository
  UpdateIngredientQuantityObtainedUseCase --> IWorkshopRepository
  UpdateWorkshopItemQuantityUseCase --> IWorkshopItemRepository
  UpdateWorkshopItemQuantityUseCase --> IWorkshopRepository
  UpdateWorkshopItemQuantityUseCase --> WorkshopQuantities
  UpdateWorkshopTagUseCase --> IWorkshopTagRepository
  UpdateWorkshopUseCase --> IWorkshopReader
  UpdateWorkshopUseCase --> IWorkshopRepository
  WorkshopItemContent --> WorkshopIngredientNode
  WorkshopItemContent --> WorkshopQuantities
  WorkshopQuantities --> WorkshopIngredientNode
```

# Dofus / Workshops

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  DofusWorkshopTagsController["DofusWorkshopTagsController"]
  DofusWorkshopsController["DofusWorkshopsController"]
  end
  subgraph Application
  AddBreedsToWorkshopUseCase["AddBreedsToWorkshopUseCase"]
  AddItemsToWorkshopUseCase["AddItemsToWorkshopUseCase"]
  AddJobsToWorkshopUseCase["AddJobsToWorkshopUseCase"]
  AddTagsToWorkshopUseCase["AddTagsToWorkshopUseCase"]
  AddWorkshopLinkUseCase["AddWorkshopLinkUseCase"]
  CraftIngredientUseCase["CraftIngredientUseCase"]
  CreateWorkshopCommand["CreateWorkshopCommand"]
  CreateWorkshopTagCommand["CreateWorkshopTagCommand"]
  CreateWorkshopTagUseCase["CreateWorkshopTagUseCase"]
  CreateWorkshopUseCase["CreateWorkshopUseCase"]
  DeleteWorkshopItemUseCase["DeleteWorkshopItemUseCase"]
  DeleteWorkshopLinkUseCase["DeleteWorkshopLinkUseCase"]
  DeleteWorkshopTagUseCase["DeleteWorkshopTagUseCase"]
  DeleteWorkshopUseCase["DeleteWorkshopUseCase"]
  GetWorkshopDetailUseCase["GetWorkshopDetailUseCase"]
  IWorkshopItemRepository(["IWorkshopItemRepository"])
  IWorkshopReader(["IWorkshopReader"])
  IWorkshopRepository(["IWorkshopRepository"])
  IWorkshopTagRepository(["IWorkshopTagRepository"])
  ImportWorkshopCommand["ImportWorkshopCommand"]
  ImportWorkshopLink["ImportWorkshopLink"]
  ImportWorkshopUseCase["ImportWorkshopUseCase"]
  ListWorkshopTagsUseCase["ListWorkshopTagsUseCase"]
  ListWorkshopsUseCase["ListWorkshopsUseCase"]
  RemoveBreedFromWorkshopUseCase["RemoveBreedFromWorkshopUseCase"]
  RemoveJobFromWorkshopUseCase["RemoveJobFromWorkshopUseCase"]
  RemoveTagFromWorkshopUseCase["RemoveTagFromWorkshopUseCase"]
  SearchCraftableItemsUseCase["SearchCraftableItemsUseCase"]
  UncraftIngredientUseCase["UncraftIngredientUseCase"]
  UpdateIngredientQuantityObtainedUseCase["UpdateIngredientQuantityObtainedUseCase"]
  UpdateWorkshopCommand["UpdateWorkshopCommand"]
  UpdateWorkshopItemQuantityUseCase["UpdateWorkshopItemQuantityUseCase"]
  UpdateWorkshopLinkUseCase["UpdateWorkshopLinkUseCase"]
  UpdateWorkshopTagCommand["UpdateWorkshopTagCommand"]
  UpdateWorkshopTagUseCase["UpdateWorkshopTagUseCase"]
  UpdateWorkshopUseCase["UpdateWorkshopUseCase"]
  WorkshopDetailView["WorkshopDetailView"]
  WorkshopErrors["WorkshopErrors"]
  WorkshopIngredientView["WorkshopIngredientView"]
  WorkshopItemQuantity["WorkshopItemQuantity"]
  WorkshopItemView["WorkshopItemView"]
  WorkshopLinkView["WorkshopLinkView"]
  WorkshopTagView["WorkshopTagView"]
  WorkshopView["WorkshopView"]
  end
  subgraph Domain
  Workshop["Workshop"]
  WorkshopIngredientNode["WorkshopIngredientNode"]
  WorkshopItemContent["WorkshopItemContent"]
  WorkshopLink["WorkshopLink"]
  WorkshopLinkSource["WorkshopLinkSource"]
  WorkshopLinks["WorkshopLinks"]
  WorkshopQuantities["WorkshopQuantities"]
  WorkshopTag["WorkshopTag"]
  end
  subgraph Infrastructure
  PostgresWorkshopItemRepository["PostgresWorkshopItemRepository"]
  PostgresWorkshopReader["PostgresWorkshopReader"]
  PostgresWorkshopRepository["PostgresWorkshopRepository"]
  PostgresWorkshopTagRepository["PostgresWorkshopTagRepository"]
  end
  AddBreedsToWorkshopUseCase --> IWorkshopReader
  AddBreedsToWorkshopUseCase --> IWorkshopRepository
  AddItemsToWorkshopUseCase --> IWorkshopItemRepository
  AddItemsToWorkshopUseCase --> IWorkshopReader
  AddItemsToWorkshopUseCase --> IWorkshopRepository
  AddJobsToWorkshopUseCase --> IWorkshopReader
  AddJobsToWorkshopUseCase --> IWorkshopRepository
  AddTagsToWorkshopUseCase --> IWorkshopRepository
  AddWorkshopLinkUseCase --> IWorkshopRepository
  AddWorkshopLinkUseCase --> WorkshopLinks
  CraftIngredientUseCase --> IWorkshopItemRepository
  CraftIngredientUseCase --> IWorkshopReader
  CraftIngredientUseCase --> IWorkshopRepository
  CreateWorkshopTagUseCase --> IWorkshopTagRepository
  CreateWorkshopTagUseCase --> WorkshopTag
  CreateWorkshopUseCase --> IWorkshopRepository
  CreateWorkshopUseCase --> Workshop
  DeleteWorkshopItemUseCase --> IWorkshopItemRepository
  DeleteWorkshopItemUseCase --> IWorkshopRepository
  DeleteWorkshopLinkUseCase --> IWorkshopRepository
  DeleteWorkshopTagUseCase --> IWorkshopTagRepository
  DeleteWorkshopUseCase --> IWorkshopRepository
  DofusWorkshopTagsController --> CreateWorkshopTagUseCase
  DofusWorkshopTagsController --> DeleteWorkshopTagUseCase
  DofusWorkshopTagsController --> ListWorkshopTagsUseCase
  DofusWorkshopTagsController --> UpdateWorkshopTagUseCase
  DofusWorkshopsController --> AddBreedsToWorkshopUseCase
  DofusWorkshopsController --> AddItemsToWorkshopUseCase
  DofusWorkshopsController --> AddJobsToWorkshopUseCase
  DofusWorkshopsController --> AddTagsToWorkshopUseCase
  DofusWorkshopsController --> AddWorkshopLinkUseCase
  DofusWorkshopsController --> CraftIngredientUseCase
  DofusWorkshopsController --> CreateWorkshopUseCase
  DofusWorkshopsController --> DeleteWorkshopItemUseCase
  DofusWorkshopsController --> DeleteWorkshopLinkUseCase
  DofusWorkshopsController --> DeleteWorkshopUseCase
  DofusWorkshopsController --> GetWorkshopDetailUseCase
  DofusWorkshopsController --> ImportWorkshopUseCase
  DofusWorkshopsController --> ListWorkshopsUseCase
  DofusWorkshopsController --> RemoveBreedFromWorkshopUseCase
  DofusWorkshopsController --> RemoveJobFromWorkshopUseCase
  DofusWorkshopsController --> RemoveTagFromWorkshopUseCase
  DofusWorkshopsController --> SearchCraftableItemsUseCase
  DofusWorkshopsController --> UncraftIngredientUseCase
  DofusWorkshopsController --> UpdateIngredientQuantityObtainedUseCase
  DofusWorkshopsController --> UpdateWorkshopItemQuantityUseCase
  DofusWorkshopsController --> UpdateWorkshopLinkUseCase
  DofusWorkshopsController --> UpdateWorkshopUseCase
  GetWorkshopDetailUseCase --> IWorkshopReader
  IWorkshopItemRepository --> WorkshopItemContent
  IWorkshopRepository --> Workshop
  IWorkshopRepository --> WorkshopLink
  IWorkshopTagRepository --> WorkshopTag
  ImportWorkshopCommand --> ImportWorkshopLink
  ImportWorkshopUseCase --> IWorkshopItemRepository
  ImportWorkshopUseCase --> IWorkshopReader
  ImportWorkshopUseCase --> IWorkshopRepository
  ImportWorkshopUseCase --> IWorkshopTagRepository
  ImportWorkshopUseCase --> Workshop
  ImportWorkshopUseCase --> WorkshopLink
  ImportWorkshopUseCase --> WorkshopLinks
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
  PostgresWorkshopRepository --> WorkshopLink
  PostgresWorkshopTagRepository -.-> IWorkshopTagRepository
  PostgresWorkshopTagRepository --> WorkshopTag
  RemoveBreedFromWorkshopUseCase --> IWorkshopRepository
  RemoveJobFromWorkshopUseCase --> IWorkshopRepository
  RemoveTagFromWorkshopUseCase --> IWorkshopRepository
  SearchCraftableItemsUseCase --> IWorkshopReader
  UncraftIngredientUseCase --> IWorkshopItemRepository
  UncraftIngredientUseCase --> IWorkshopRepository
  UpdateIngredientQuantityObtainedUseCase --> IWorkshopItemRepository
  UpdateIngredientQuantityObtainedUseCase --> IWorkshopRepository
  UpdateWorkshopItemQuantityUseCase --> IWorkshopItemRepository
  UpdateWorkshopItemQuantityUseCase --> IWorkshopRepository
  UpdateWorkshopItemQuantityUseCase --> WorkshopQuantities
  UpdateWorkshopLinkUseCase --> IWorkshopRepository
  UpdateWorkshopLinkUseCase --> WorkshopLinks
  UpdateWorkshopTagUseCase --> IWorkshopTagRepository
  UpdateWorkshopUseCase --> IWorkshopReader
  UpdateWorkshopUseCase --> IWorkshopRepository
  WorkshopItemContent --> WorkshopIngredientNode
  WorkshopItemContent --> WorkshopQuantities
  WorkshopLink --> WorkshopLinkSource
  WorkshopQuantities --> WorkshopIngredientNode
```

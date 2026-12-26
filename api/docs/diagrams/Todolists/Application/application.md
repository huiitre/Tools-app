# Todolists / Application

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Application
  CreateTodoCommand["CreateTodoCommand"]
  CreateTodoUseCase["CreateTodoUseCase"]
  CreateTodolistCommand["CreateTodolistCommand"]
  CreateTodolistUseCase["CreateTodolistUseCase"]
  DeleteTodoUseCase["DeleteTodoUseCase"]
  DeleteTodolistUseCase["DeleteTodolistUseCase"]
  ITodoRepository(["ITodoRepository"])
  ITodolistRepository(["ITodolistRepository"])
  LinkableModule["LinkableModule"]
  ListMyTodolistsUseCase["ListMyTodolistsUseCase"]
  ListTodosUseCase["ListTodosUseCase"]
  TodoView["TodoView"]
  TodolistErrors["TodolistErrors"]
  TodolistView["TodolistView"]
  UpdateTodoCommand["UpdateTodoCommand"]
  UpdateTodoUseCase["UpdateTodoUseCase"]
  UpdateTodolistCommand["UpdateTodolistCommand"]
  UpdateTodolistUseCase["UpdateTodolistUseCase"]
  end
  CreateTodoUseCase --> ITodoRepository
  CreateTodoUseCase --> ITodolistRepository
  CreateTodolistUseCase --> ITodolistRepository
  DeleteTodoUseCase --> ITodoRepository
  DeleteTodolistUseCase --> ITodolistRepository
  ListMyTodolistsUseCase --> ITodolistRepository
  ListTodosUseCase --> ITodoRepository
  ListTodosUseCase --> ITodolistRepository
  UpdateTodoUseCase --> ITodoRepository
  UpdateTodolistUseCase --> ITodolistRepository
```

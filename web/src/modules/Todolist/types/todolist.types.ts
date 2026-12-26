// Miroir des vues de l'API (`TodolistView`, `TodoView`).

export type TodoPriority = 'NORMAL' | 'HAUT' | 'URGENT'

export interface Todolist {
  id: number
  name: string
  active: boolean
  favorite: boolean
  colorHex: string
  displayOrder: number
  // Module qui affiche la liste dans son en-tête.
  moduleCode: string | null
}

export interface Todo {
  id: number
  todolistId: number
  name: string
  description: string | null
  completed: boolean
  displayOrder: number
  priority: TodoPriority
}

// Modification partielle : un champ absent reste inchangé côté API.
export type TodolistPatch = Partial<Omit<Todolist, 'id'>>
export type TodoPatch = Partial<Pick<Todo, 'name' | 'description' | 'completed' | 'displayOrder' | 'priority'>>

export interface NewTodo {
  name: string
  description?: string
  priority?: TodoPriority
}

export type TodoFilter = 'open' | 'done' | 'all'
export type TodoSort = 'manual' | 'priority'

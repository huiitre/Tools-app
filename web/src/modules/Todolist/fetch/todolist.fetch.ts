//* Module Todolist, servi par l'API Core. Créations, modifications et suppressions répondent sans corps.
import { clientCore } from '@/services/axiosInstance'
import type { Todo, TodoPatch, TodoPriority, Todolist, TodolistPatch } from '../types/todolist.types'

export async function fetchTodolists(): Promise<Todolist[]> {
  const { data } = await clientCore.get<Todolist[]>('/todolists')
  return data
}

export async function createTodolist(payload: { name: string; colorHex?: string; displayOrder?: number; moduleCode?: string }): Promise<void> {
  await clientCore.post('/todolists', payload)
}

export async function updateTodolist(todolistId: number, patch: TodolistPatch): Promise<void> {
  // L'API ignore un champ null : une chaîne vide retire le module.
  const payload = patch.moduleCode === null ? { ...patch, moduleCode: '' } : patch
  await clientCore.patch(`/todolists/${todolistId}`, payload)
}

export async function deleteTodolist(todolistId: number): Promise<void> {
  await clientCore.delete(`/todolists/${todolistId}`)
}

export async function fetchTodos(todolistId: number): Promise<Todo[]> {
  const { data } = await clientCore.get<Todo[]>(`/todolists/${todolistId}/todos`)
  return data
}

export async function createTodo(
  todolistId: number,
  payload: { name: string; description?: string | null; priority?: TodoPriority; displayOrder?: number },
): Promise<void> {
  await clientCore.post(`/todolists/${todolistId}/todos`, payload)
}

export async function updateTodo(todolistId: number, todoId: number, patch: TodoPatch): Promise<void> {
  await clientCore.patch(`/todolists/${todolistId}/todos/${todoId}`, patch)
}

export async function deleteTodo(todolistId: number, todoId: number): Promise<void> {
  await clientCore.delete(`/todolists/${todolistId}/todos/${todoId}`)
}

import { defineStore } from 'pinia'
import {
  createTodo,
  createTodolist,
  deleteTodo,
  deleteTodolist,
  fetchTodolists,
  fetchTodos,
  updateTodo,
  updateTodolist,
} from './fetch/todolist.fetch'
import type { NewTodo, Todo, TodoPatch, TodoPriority, Todolist, TodolistPatch } from './types/todolist.types'
import { listsOfModule, nextDisplayOrder } from './utils/todolist.utils'
import { DisplayableError } from '@/services/DisplayableError'

const SELECTED_KEY = 'todolist.selected'

/**
 * Todolists et leurs todos. Les modifications sont optimistes : l'écran change tout de suite, et
 * revient à l'état précédent si l'API refuse. Les créations répondent sans corps : la liste
 * concernée est relue pour obtenir l'identifiant attribué.
 */
export const useTodolistStore = defineStore('todolist', {
  state: () => ({
    todolists: [] as Todolist[],
    todos: {} as Record<number, Todo[]>,
    loaded: false,
    loading: false,
    error: null as string | null,
    selectedId: Number(localStorage.getItem(SELECTED_KEY)) || null as number | null,
  }),

  getters: {
    selected(state): Todolist | null {
      return state.todolists.find(list => list.id === state.selectedId) ?? null
    },
    todosOf: state => (todolistId: number): Todo[] => state.todos[todolistId] ?? [],
    remainingOf: state => (todolistId: number): number =>
      (state.todos[todolistId] ?? []).filter(todo => !todo.completed).length,
    listsOf: state => (moduleCode: string): Todolist[] => listsOfModule(state.todolists, moduleCode),
  },

  actions: {
    async ensureLoaded() {
      if (this.loaded || this.loading) return
      await this.reload()
    },

    // Les todos de toutes les listes sont chargés d'emblée : la colonne affiche ce qu'il reste à faire.
    async reload() {
      this.loading = true
      this.error = null
      try {
        this.todolists = await fetchTodolists()
        const entries = await Promise.all(
          this.todolists.map(async list => [list.id, await fetchTodos(list.id)] as const),
        )
        this.todos = Object.fromEntries(entries)
        if (!this.selected) this.select(this.todolists.find(list => list.active)?.id ?? null)
        this.loaded = true
      } catch {
        this.error = 'Impossible de charger vos listes.'
      } finally {
        this.loading = false
      }
    },

    select(todolistId: number | null) {
      this.selectedId = todolistId
      if (todolistId === null) localStorage.removeItem(SELECTED_KEY)
      else localStorage.setItem(SELECTED_KEY, String(todolistId))
    },

    // open : faux pour ne pas changer la liste affichée sur la page To-do.
    async createList(name: string, colorHex: string, open = true, moduleCode?: string) {
      const knownIds = new Set(this.todolists.map(list => list.id))
      await createTodolist({ name, colorHex, moduleCode, displayOrder: nextDisplayOrder(this.todolists) })
      this.todolists = await fetchTodolists()
      const created = this.todolists.find(list => !knownIds.has(list.id))
      if (created) {
        this.todos[created.id] = []
        if (open) this.select(created.id)
      }
      return created
    },

    async updateList(todolistId: number, patch: TodolistPatch) {
      const index = this.todolists.findIndex(list => list.id === todolistId)
      if (index < 0) return
      const previous = this.todolists[index]
      this.todolists[index] = { ...previous, ...patch }
      try {
        await updateTodolist(todolistId, patch)
      } catch (error) {
        this.todolists[this.todolists.findIndex(list => list.id === todolistId)] = previous
        throw error
      }
    },

    // Une liste archivée ne peut pas rester favorite (règle de l'API) : les deux partent ensemble.
    async setArchived(todolistId: number, archived: boolean) {
      await this.updateList(todolistId, archived ? { active: false, favorite: false } : { active: true })
    },

    async removeList(todolistId: number) {
      await deleteTodolist(todolistId)
      this.todolists = this.todolists.filter(list => list.id !== todolistId)
      delete this.todos[todolistId]
      if (this.selectedId === todolistId) this.select(this.todolists.find(list => list.active)?.id ?? null)
    },

    async reorderLists(orderedIds: number[]) {
      const changes = orderedIds
        .map((id, displayOrder) => ({ id, displayOrder }))
        .filter(change => this.todolists.find(list => list.id === change.id)?.displayOrder !== change.displayOrder)
      if (!changes.length) return

      const previous = this.todolists
      this.todolists = this.todolists.map(list => {
        const change = changes.find(candidate => candidate.id === list.id)
        return change ? { ...list, displayOrder: change.displayOrder } : list
      })
      try {
        await Promise.all(changes.map(change => updateTodolist(change.id, { displayOrder: change.displayOrder })))
      } catch (error) {
        this.todolists = previous
        throw error
      }
    },

    async loadTodos(todolistId: number) {
      this.todos[todolistId] = await fetchTodos(todolistId)
    },

    async addTodo(todolistId: number, name: string, priority: TodoPriority | null) {
      await this.addTodos(todolistId, [{ name, priority: priority ?? undefined }])
    },

    // Une par une, dans l'ordre donné ; la liste est relue même si l'une d'elles est refusée.
    async addTodos(todolistId: number, todos: NewTodo[]) {
      const firstOrder = nextDisplayOrder(this.todosOf(todolistId))
      try {
        for (const [index, todo] of todos.entries()) await createTodo(todolistId, { ...todo, displayOrder: firstOrder + index })
      } finally {
        await this.loadTodos(todolistId)
      }
    },

    async updateTodo(todolistId: number, todoId: number, patch: TodoPatch) {
      const todos = this.todos[todolistId] ?? []
      const previous = todos.find(todo => todo.id === todoId)
      if (!previous) return
      this.todos[todolistId] = todos.map(todo => (todo.id === todoId ? { ...todo, ...patch } : todo))
      try {
        await updateTodo(todolistId, todoId, patch)
      } catch (error) {
        this.todos[todolistId] = (this.todos[todolistId] ?? []).map(todo => (todo.id === todoId ? previous : todo))
        throw error
      }
    },

    async removeTodo(todolistId: number, todoId: number) {
      const previous = this.todos[todolistId] ?? []
      this.todos[todolistId] = previous.filter(todo => todo.id !== todoId)
      try {
        await deleteTodo(todolistId, todoId)
      } catch (error) {
        this.todos[todolistId] = previous
        throw error
      }
    },

    // Supprime d'un coup les tâches terminées : un appel par tâche, l'API n'a pas de suppression groupée.
    async clearCompleted(todolistId: number) {
      const previous = this.todos[todolistId] ?? []
      const completed = previous.filter(todo => todo.completed)
      this.todos[todolistId] = previous.filter(todo => !todo.completed)
      const results = await Promise.allSettled(completed.map(todo => deleteTodo(todolistId, todo.id)))
      if (results.some(result => result.status === 'rejected')) {
        await this.loadTodos(todolistId)
        throw new DisplayableError('Certaines tâches terminées n\'ont pas pu être supprimées.')
      }
      return completed.length
    },

    async applyTodoOrder(todolistId: number, changes: { id: number; displayOrder: number }[]) {
      if (!changes.length) return
      const previous = this.todos[todolistId] ?? []
      this.todos[todolistId] = previous.map(todo => {
        const change = changes.find(candidate => candidate.id === todo.id)
        return change ? { ...todo, displayOrder: change.displayOrder } : todo
      })
      try {
        await Promise.all(changes.map(change => updateTodo(todolistId, change.id, { displayOrder: change.displayOrder })))
      } catch (error) {
        this.todos[todolistId] = previous
        throw error
      }
    },
  },
})

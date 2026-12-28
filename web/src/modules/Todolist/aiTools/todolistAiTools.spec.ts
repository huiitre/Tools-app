import { createPinia, setActivePinia } from 'pinia'
import { beforeEach, describe, expect, it, vi } from 'vitest'

vi.hoisted(() => vi.stubGlobal('localStorage', { getItem: () => null, setItem: () => undefined, removeItem: () => undefined }))
vi.mock('../fetch/todolist.fetch')

import { useAuthStore } from '@/modules/Auth/auth.store'
import { ApiException } from '@/services/ApiException'
import * as api from '../fetch/todolist.fetch'
import { useTodolistStore } from '../todolist.store'
import type { Todo, Todolist } from '../types/todolist.types'
import { TODOLIST_AI_TOOLS } from './todolistAiTools'

const call = (name: string, args: object = {}): Promise<any> => TODOLIST_AI_TOOLS.tools.find(tool => tool.name === name)!.run(args)

let lists: Todolist[]
let todos: Todo[]

const list = (id: number, name: string): Todolist => ({ id, name, active: true, favorite: false, colorHex: '#FFFFFF', displayOrder: id, moduleCode: null })
const todo = (id: number, name: string, completed = false): Todo => ({ id, todolistId: 1, name, description: 'Avant', completed, displayOrder: id, priority: 'NORMAL' })

describe('outils IA Todolist', () => {
  // Fausse API en mémoire : mêmes réponses sans corps que la vraie.
  beforeEach(() => {
    setActivePinia(createPinia())
    vi.clearAllMocks()
    lists = [list(1, 'Courses'), list(2, 'Travail')]
    todos = [todo(10, 'Pain'), todo(11, 'Lait entier'), todo(12, 'Œufs', true)]
    vi.mocked(api.fetchTodolists).mockImplementation(async () => lists.map(entry => ({ ...entry })))
    vi.mocked(api.fetchTodos).mockImplementation(async listId => todos.filter(entry => entry.todolistId === listId).map(entry => ({ ...entry })))
    vi.mocked(api.createTodolist).mockImplementation(async payload => { lists.push({ ...list(3, payload.name), colorHex: payload.colorHex!, moduleCode: payload.moduleCode ?? null }) })
    vi.mocked(api.createTodo).mockImplementation(async (todolistId, payload) => {
      todos.push({ ...todo(20 + todos.length, payload.name), todolistId, description: payload.description ?? null, priority: payload.priority ?? 'NORMAL', displayOrder: payload.displayOrder ?? 0 })
    })
  })

  it('crée une liste sans changer celle affichée, puis la remplit dans l\'ordre', async () => {
    const store = useTodolistStore()
    await store.ensureLoaded()
    expect(await call('todolist_create_list', { name: ' Ingénieurs ' })).toMatchObject({ id: '#3', name: 'Ingénieurs' })
    expect(store.selectedId).toBe(1)

    await call('todolist_add_tasks', { list: 'ingenieurs', tasks: [{ name: 'Ram Tah', description: '50 données', priority: 'urgente' }, { name: 'Selene Jean' }] })
    expect(await call('todolist_tasks', { list: '#3' })).toMatchObject({
      tasks: [{ name: 'Ram Tah', description: '50 données', priority: 'urgente' }, { name: 'Selene Jean', priority: 'normale' }],
    })
    await expect(call('todolist_create_list', { name: 'Courses' })).rejects.toThrow('existe déjà')
  })

  it('ne modifie rien si une seule tâche est inconnue, et n\'envoie que les champs donnés', async () => {
    await expect(call('todolist_update_tasks', { list: 'Courses', tasks: [{ task: 'Pain', completed: true }, { task: 'Riz', completed: true }] })).rejects.toThrow('introuvable')
    expect(api.updateTodo).not.toHaveBeenCalled()

    await call('todolist_update_tasks', { list: 'Courses', tasks: [{ task: 'lait', description: '', priority: 'haute' }, { task: 'œufs', completed: false }] })
    expect(vi.mocked(api.updateTodo).mock.calls).toEqual([[1, 11, { description: '', priority: 'HAUT' }], [1, 12, { completed: false }]])
  })

  it('ne supprime que sur un nom complet ou un id', async () => {
    await expect(call('todolist_delete_tasks', { list: 'Courses', tasks: ['lait'] })).rejects.toThrow('« Lait entier »')
    lists.push(list(4, 'Courses'))
    await expect(call('todolist_delete_list', { list: 'Courses' })).rejects.toThrow('#1, #4')
    expect(api.deleteTodo).not.toHaveBeenCalled()
    expect(api.deleteTodolist).not.toHaveBeenCalled()

    await call('todolist_delete_tasks', { list: '#1', tasks: ['lait entier'] })
    expect(vi.mocked(api.deleteTodo).mock.calls).toEqual([[1, 11]])
    expect(await call('todolist_delete_list', { list: '#4' })).toMatchObject({ name: 'Courses', deletedTasks: 0 })
    expect(vi.mocked(api.deleteTodolist).mock.calls).toEqual([[4]])
  })

  it('archive en retirant des favorites et met des tâches en tête', async () => {
    await call('todolist_update_list', { list: 'Travail', archived: true })
    expect(api.updateTodolist).toHaveBeenCalledWith(2, { active: false, favorite: false })
    expect(await call('todolist_order_tasks', { list: 'Courses', tasks: ['Lait entier'] })).toMatchObject({ tasks: ['Lait entier', 'Pain'] })
    expect(vi.mocked(api.updateTodo).mock.calls).toEqual([[1, 11, { displayOrder: 0 }], [1, 10, { displayOrder: 1 }], [1, 12, { displayOrder: 2 }]])
  })

  it('lie une liste à un module ouvert, et retire le lien', async () => {
    const role = { active: true, code: 'USER' }
    useAuthStore().user = { modules: [
      { id: '1', code: 'elite_dangerous', name: 'Elite Dangerous', active: true, role },
      { id: '2', code: 'todolist', name: 'TodoList', active: true, role },
    ] } as never
    await call('todolist_create_list', { name: 'Ingénieurs', module: 'elite' })
    expect(await call('todolist_lists')).toMatchObject({ lists: [{}, {}, { name: 'Ingénieurs', module: 'Elite Dangerous' }] })
    await call('todolist_update_list', { list: 'Ingénieurs', module: 'aucun' })
    expect(api.updateTodolist).toHaveBeenLastCalledWith(3, { moduleCode: null })
    await expect(call('todolist_update_list', { list: 'Courses', module: 'todolist' })).rejects.toThrow('introuvable')
  })

  it("rend le message de l'API et relit la liste après un ajout refusé", async () => {
    vi.mocked(api.createTodo).mockRejectedValueOnce(new ApiException('Accès refusé', 403))
    await expect(call('todolist_add_tasks', { list: 'Courses', tasks: [{ name: 'Riz' }] })).rejects.toThrow('Accès refusé')
    expect(api.fetchTodos).toHaveBeenLastCalledWith(1)
  })
})

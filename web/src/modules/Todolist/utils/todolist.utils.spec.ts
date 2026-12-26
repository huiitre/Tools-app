import { describe, expect, it } from 'vitest'
import type { Todo, Todolist } from '../types/todolist.types'
import {
  groupByModule,
  groupTodolists,
  linkableModules,
  listsOfModule,
  nextDisplayOrder,
  nextPriority,
  parseQuickAdd,
  progress,
  reorderedTodos,
  visibleTodos,
} from './todolist.utils'

// Forme exacte des réponses de GET /todolists et GET /todolists/{id}/todos.
const todo = (overrides: Partial<Todo>): Todo => ({
  id: 1,
  todolistId: 1,
  name: 'Tâche',
  description: null,
  completed: false,
  displayOrder: 0,
  priority: 'NORMAL',
  ...overrides,
})

const list = (overrides: Partial<Todolist>): Todolist => ({
  id: 1,
  name: 'Liste',
  active: true,
  favorite: false,
  colorHex: '#FFFFFF',
  displayOrder: 0,
  moduleCode: null,
  ...overrides,
})

describe('listes d\'un module', () => {
  it('favorites d\'abord, sans les archivées ni celles d\'un autre module', () => {
    const lists = [
      list({ id: 1, moduleCode: 'dofus' }),
      list({ id: 2, moduleCode: 'elite_dangerous' }),
      list({ id: 3, moduleCode: 'elite_dangerous', favorite: true, displayOrder: 5 }),
      list({ id: 4, moduleCode: 'elite_dangerous', active: false }),
      list({ id: 5 }),
    ]
    expect(listsOfModule(lists, 'elite_dangerous').map(entry => entry.id)).toEqual([3, 2])
  })

  it('range les listes par module, favorites d\'abord, « Sans module » à la fin', () => {
    const role = { id: '1', code: 'USER', name: '', description: '', active: true }
    const modules = [{ id: '1', code: 'elite_dangerous', name: 'Elite Dangerous', description: '', active: true, role }]
    const lists = [
      list({ id: 1 }),
      list({ id: 2, moduleCode: 'elite_dangerous', displayOrder: 1 }),
      list({ id: 3, moduleCode: 'elite_dangerous', displayOrder: 2, favorite: true }),
      list({ id: 4, moduleCode: 'bourse' }),
      list({ id: 5, moduleCode: 'bourse', active: false }),
    ]
    expect(groupByModule(lists, modules).map(group => [group.name, group.lists.map(entry => entry.id)])).toEqual([
      ['bourse', [4]],
      ['Elite Dangerous', [3, 2]],
      ['Sans module', [1]],
    ])
  })

  it('ne propose que les modules ouverts, jamais la To-do', () => {
    const role = { id: '1', code: 'READ_ONLY', name: '', description: '', active: true }
    const module = (code: string, active = true) => ({ id: code, code, name: code, description: '', active, role })
    const modules = [module('todolist'), module('dofus'), module('riot', false), { ...module('bourse'), role: { ...role, active: false } }]
    expect(linkableModules(modules).map(entry => entry.code)).toEqual(['dofus'])
  })
})

describe('parseQuickAdd', () => {
  it('sans marqueur, garde le nom et ne fixe pas de priorité', () => {
    expect(parseQuickAdd('  Acheter du pain  ')).toEqual({ name: 'Acheter du pain', priority: null })
  })

  it('« ! » en tête donne une priorité haute, « !! » une urgente', () => {
    expect(parseQuickAdd('! Payer le loyer')).toEqual({ name: 'Payer le loyer', priority: 'HAUT' })
    expect(parseQuickAdd('!!Appeler le médecin')).toEqual({ name: 'Appeler le médecin', priority: 'URGENT' })
  })

  it('un « ! » final reste de la ponctuation', () => {
    expect(parseQuickAdd('Rappeler le garage !')).toEqual({ name: 'Rappeler le garage !', priority: null })
  })
})

describe('nextPriority', () => {
  it('tourne Normale → Haute → Urgente → Normale', () => {
    expect(nextPriority('NORMAL')).toBe('HAUT')
    expect(nextPriority('HAUT')).toBe('URGENT')
    expect(nextPriority('URGENT')).toBe('NORMAL')
  })
})

describe('groupTodolists', () => {
  it('sépare favorites, autres et archivées, chacune dans son ordre', () => {
    const groups = groupTodolists([
      list({ id: 1, name: 'B', displayOrder: 2 }),
      list({ id: 2, name: 'Fav', favorite: true, displayOrder: 5 }),
      list({ id: 3, name: 'A', displayOrder: 1 }),
      list({ id: 4, name: 'Vieille', active: false }),
    ])

    expect(groups.favorites.map(l => l.name)).toEqual(['Fav'])
    expect(groups.others.map(l => l.name)).toEqual(['A', 'B'])
    expect(groups.archived.map(l => l.name)).toEqual(['Vieille'])
  })
})

describe('visibleTodos', () => {
  const todos = [
    todo({ id: 1, name: 'Pain', displayOrder: 0 }),
    todo({ id: 2, name: 'Œufs', displayOrder: 1, priority: 'URGENT' }),
    todo({ id: 3, name: 'Lait', displayOrder: 2, completed: true }),
    todo({ id: 4, name: 'Café', displayOrder: 3, description: 'grains, pas moulu', priority: 'HAUT' }),
  ]

  it('filtre les tâches à faire ou terminées', () => {
    expect(visibleTodos(todos, 'open', 'manual', '').map(t => t.id)).toEqual([1, 2, 4])
    expect(visibleTodos(todos, 'done', 'manual', '').map(t => t.id)).toEqual([3])
  })

  it('met toujours les terminées après les ouvertes', () => {
    expect(visibleTodos(todos, 'all', 'manual', '').map(t => t.id)).toEqual([1, 2, 4, 3])
  })

  it('trie par priorité puis par ordre manuel', () => {
    expect(visibleTodos(todos, 'open', 'priority', '').map(t => t.id)).toEqual([2, 4, 1])
  })

  it('cherche sans accent ni ligature, dans le nom et la description', () => {
    expect(visibleTodos(todos, 'all', 'manual', 'oeuf').map(t => t.id)).toEqual([2])
    expect(visibleTodos(todos, 'all', 'manual', 'MOULU').map(t => t.id)).toEqual([4])
  })
})

describe('progress', () => {
  it('compte les terminées et arrondit le pourcentage', () => {
    expect(progress([todo({ completed: true }), todo({}), todo({})])).toEqual({ done: 1, total: 3, percent: 33 })
  })

  it('vaut 0 % sur une liste vide', () => {
    expect(progress([])).toEqual({ done: 0, total: 0, percent: 0 })
  })
})

describe('nextDisplayOrder', () => {
  it('place à la suite du plus grand ordre, 0 sur une liste vide', () => {
    expect(nextDisplayOrder([{ displayOrder: 4 }, { displayOrder: 1 }])).toBe(5)
    expect(nextDisplayOrder([])).toBe(0)
  })
})

describe('reorderedTodos', () => {
  it('renumérote les ouvertes, garde les terminées derrière, et ne renvoie que ce qui change', () => {
    const todos = [
      todo({ id: 1, displayOrder: 0 }),
      todo({ id: 2, displayOrder: 1 }),
      todo({ id: 3, displayOrder: 2 }),
      todo({ id: 9, displayOrder: 3, completed: true }),
    ]

    expect(reorderedTodos(todos, [2, 1, 3])).toEqual([
      { id: 2, displayOrder: 0 },
      { id: 1, displayOrder: 1 },
    ])
  })
})

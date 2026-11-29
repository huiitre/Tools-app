import { describe, expect, it } from 'vitest'
import type { Todo, Todolist } from '../types/todolist.types'
import {
  groupTodolists,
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
  ...overrides,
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

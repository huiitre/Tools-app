import { normalizeSearchText } from '@/utils/searchNormalize'
import type { Todo, TodoFilter, TodoPriority, TodoSort, Todolist } from '../types/todolist.types'

export const PRIORITIES: TodoPriority[] = ['NORMAL', 'HAUT', 'URGENT']

export const PRIORITY_LABELS: Record<TodoPriority, string> = {
  NORMAL: 'Normale',
  HAUT: 'Haute',
  URGENT: 'Urgente',
}

const PRIORITY_RANK: Record<TodoPriority, number> = { URGENT: 0, HAUT: 1, NORMAL: 2 }

// Clic sur le badge : Normale → Haute → Urgente → Normale.
export function nextPriority(priority: TodoPriority): TodoPriority {
  return PRIORITIES[(PRIORITIES.indexOf(priority) + 1) % PRIORITIES.length]
}

// Saisie rapide : « !! » en tête = urgente, « ! » = haute, retiré du nom. Seulement en tête :
// un « ! » final est de la ponctuation (« Rappeler le garage ! »).
export function parseQuickAdd(input: string): { name: string; priority: TodoPriority | null } {
  const trimmed = input.trim()
  const match = trimmed.match(/^(!{1,2})\s*(.*)$/)
  if (!match) return { name: trimmed, priority: null }

  return { name: match[2].trim(), priority: match[1].length === 2 ? 'URGENT' : 'HAUT' }
}

// Couleurs proposées à la création ; la couleur se change ensuite librement dans l'en-tête.
const PALETTE = ['#3B82F6', '#22C55E', '#F59E0B', '#EF4444', '#A855F7', '#14B8A6', '#EC4899', '#64748B']

export function nextListColor(todolists: Todolist[]): string {
  return PALETTE[todolists.length % PALETTE.length]
}

export function byDisplayOrder<T extends { displayOrder: number; id: number }>(left: T, right: T): number {
  return left.displayOrder - right.displayOrder || left.id - right.id
}

// Favorites puis les autres, chacune dans son ordre d'affichage ; les archivées à part.
export function groupTodolists(todolists: Todolist[]) {
  const sorted = [...todolists].sort(byDisplayOrder)
  return {
    favorites: sorted.filter(list => list.active && list.favorite),
    others: sorted.filter(list => list.active && !list.favorite),
    archived: sorted.filter(list => !list.active),
  }
}


// Les tâches terminées sont toujours rendues après les tâches ouvertes.
export function visibleTodos(todos: Todo[], filter: TodoFilter, sort: TodoSort, search: string): Todo[] {
  const query = normalizeSearchText(search.trim())
  const matches = (todo: Todo) =>
    !query || normalizeSearchText(todo.name).includes(query) || normalizeSearchText(todo.description ?? '').includes(query)

  const compare = (left: Todo, right: Todo) =>
    sort === 'priority'
      ? PRIORITY_RANK[left.priority] - PRIORITY_RANK[right.priority] || byDisplayOrder(left, right)
      : byDisplayOrder(left, right)

  return todos
    .filter(todo => (filter === 'open' ? !todo.completed : filter === 'done' ? todo.completed : true))
    .filter(matches)
    .sort((left, right) => Number(left.completed) - Number(right.completed) || compare(left, right))
}

export function progress(todos: Todo[]): { done: number; total: number; percent: number } {
  const done = todos.filter(todo => todo.completed).length
  return { done, total: todos.length, percent: todos.length ? Math.round((done / todos.length) * 100) : 0 }
}

// Prochain ordre d'affichage : à la suite du plus grand existant.
export function nextDisplayOrder(items: { displayOrder: number }[]): number {
  return items.reduce((max, item) => Math.max(max, item.displayOrder), -1) + 1
}

// Ordre complet après un glisser-déposer des tâches ouvertes : les terminées restent derrière.
// Ne renvoie que les tâches dont l'ordre change, pour n'envoyer que ces modifications.
export function reorderedTodos(todos: Todo[], openIdsInNewOrder: number[]): { id: number; displayOrder: number }[] {
  const completed = todos.filter(todo => todo.completed).sort(byDisplayOrder)
  const ordered = [...openIdsInNewOrder, ...completed.map(todo => todo.id)]
  const current = new Map(todos.map(todo => [todo.id, todo.displayOrder]))
  return ordered
    .map((id, index) => ({ id, displayOrder: index }))
    .filter(change => current.get(change.id) !== change.displayOrder)
}

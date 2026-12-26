import { findByName } from '@/modules/Core/AiTools/aiToolNames'
import { normalizeSearchText } from '@/utils/searchNormalize'
import { fetchTodolists } from '../fetch/todolist.fetch'
import { useTodolistStore } from '../todolist.store'
import { linkableModules } from '../utils/todolist.utils'
import { useAuthStore } from '@/modules/Auth/auth.store'
import type { TodoPriority, Todolist } from '../types/todolist.types'

interface Entry {
  id: number
  name: string
}

export type PriorityName = 'normale' | 'haute' | 'urgente'

export const PRIORITY_CODES: Record<PriorityName, TodoPriority> = { normale: 'NORMAL', haute: 'HAUT', urgente: 'URGENT' }
export const PRIORITY_NAMES: Record<TodoPriority, PriorityName> = { NORMAL: 'normale', HAUT: 'haute', URGENT: 'urgente' }

// Une liste ou une tâche, par son nom approché ou par son id (« #12 »), seul moyen de distinguer deux noms identiques.
export function findEntry<T extends Entry>(entries: T[], query: string, what: string): T {
  if (/^#\d+$/.test(query.trim())) {
    const found = entries.find(entry => `#${entry.id}` === query.trim())
    if (!found) throw new Error(`${what} introuvable : ${query}.`)
    return found
  }
  const sameName = entries.filter(entry => normalizeSearchText(entry.name.trim()) === normalizeSearchText(query.trim()))
  if (sameName.length === 1) return sameName[0]
  if (sameName.length > 1) throw new Error(`${what} : plusieurs portent le nom « ${query} ». Donne l'id : ${sameName.map(entry => `#${entry.id}`).join(', ')}.`)
  return findByName(entries, query, what, entry => [entry.name])
}

// Une suppression est définitive : le nom doit être complet.
export function findEntryToDelete<T extends Entry>(entries: T[], query: string, what: string): T {
  const found = findEntry(entries, query, what)
  if (!query.trim().startsWith('#') && normalizeSearchText(found.name.trim()) !== normalizeSearchText(query.trim())) {
    throw new Error(`Rien supprimé : donne le nom complet, « ${found.name} », ou l'id #${found.id}.`)
  }
  return found
}

export function requireDistinct(entries: Entry[]) {
  const twice = entries.find((entry, index) => entries.findIndex(other => other.id === entry.id) !== index)
  if (twice) throw new Error(`« ${twice.name} » est donnée deux fois.`)
}

export function requireName(name: string): string {
  const trimmed = name.trim()
  if (!trimmed) throw new Error('Le nom ne peut pas être vide.')
  return trimmed
}

// Module désigné par son nom ; « aucun » retire le lien.
export function findModuleCode(name: string): string | null {
  if (normalizeSearchText(name.trim()) === 'aucun') return null
  return findByName(linkableModules(useAuthStore().user?.modules ?? []), name, 'Module', module => [module.name, module.code]).code
}

export function moduleName(code: string | null): string | undefined {
  return useAuthStore().user?.modules.find(module => module.code === code)?.name ?? code ?? undefined
}

export async function readList(name: string): Promise<Todolist> {
  return findEntry(await fetchTodolists(), name, 'Liste')
}

// Avant d'écrire : listes et tâches relues, elles ont pu changer sur un autre appareil.
export async function freshStore() {
  const store = useTodolistStore()
  await store.reload()
  if (store.error) throw new Error(store.error)
  return store
}

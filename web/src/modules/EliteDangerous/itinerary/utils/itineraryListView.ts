import type { ItinerarySummary, ItineraryType } from '../types/itinerary.types'

export type ItinerarySortKey = 'updatedAt' | 'createdAt' | 'name'

export interface ItinerarySort {
  key: ItinerarySortKey
  descending: boolean
}

export const ITINERARY_SORT_LABELS: Record<ItinerarySortKey, string> = {
  updatedAt: 'Dernière utilisation',
  createdAt: "Date d'import",
  name: 'Nom',
}

const SORT_STORAGE_KEY = 'itinerary_sort'
const DEFAULT_SORT: ItinerarySort = { key: 'updatedAt', descending: true }

// Tri retenu sur ce poste ; une valeur illisible ou inconnue redonne le tri par défaut.
export function readItinerarySort(): ItinerarySort {
  try {
    const saved = JSON.parse(localStorage.getItem(SORT_STORAGE_KEY) ?? 'null') as ItinerarySort | null
    if (saved && saved.key in ITINERARY_SORT_LABELS) return { key: saved.key, descending: saved.descending === true }
  } catch {
    // Valeur illisible : tri par défaut.
  }
  return { ...DEFAULT_SORT }
}

export function saveItinerarySort(sort: ItinerarySort): void {
  localStorage.setItem(SORT_STORAGE_KEY, JSON.stringify(sort))
}

function compare(a: ItinerarySummary, b: ItinerarySummary, key: ItinerarySortKey): number {
  if (key === 'name') return a.name.localeCompare(b.name, 'fr', { numeric: true, sensitivity: 'base' })
  return Date.parse(a[key]) - Date.parse(b[key])
}

// Aucun type choisi : tous les itinéraires.
export function visibleItineraries(itineraries: ItinerarySummary[], types: ItineraryType[], sort: ItinerarySort): ItinerarySummary[] {
  const direction = sort.descending ? -1 : 1
  return itineraries
    .filter(itinerary => !types.length || types.includes(itinerary.type))
    .sort((a, b) => direction * compare(a, b, sort.key))
}

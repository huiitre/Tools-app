import type { SearchCriteria, ValueRange } from '../types/search.types'

// Un champ de saisie vidé vaut '' : ici, et seulement ici, il redevient « pas de filtre ».
export const cleanNumber = (value: number | null | string) => typeof value === 'number' && Number.isFinite(value) ? value : null
export const cleanText = (value: string | null) => value?.trim() || null
export const cleanRange = (value: ValueRange): ValueRange => ({ min: cleanNumber(value.min), max: cleanNumber(value.max) })

// Mêmes critères déjà nettoyés, sans compter le départ ni l'arrivée : une recherche système ne les garde pas.
export function sameWithoutEndpoints(a: SearchCriteria, b: SearchCriteria): boolean {
  const filters = (criteria: SearchCriteria) => JSON.stringify({ ...criteria, origin: null, destination: null })
  return filters(a) === filters(b)
}

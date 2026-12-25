import type { BodySearchCriteria, ValueRange } from '../types/search.types'

const STORAGE_KEY = 'elite_body_search'

export function emptyCriteria(): BodySearchCriteria {
  return {
    origin: null,
    destination: null,
    radius: 100,
    subtypes: [],
    atmospheres: [],
    volcanismTypes: [],
    temperature: { min: null, max: null },
    gravity: { min: null, max: null },
    distanceToArrival: { min: null, max: null },
    pressure: { min: null, max: null },
    minBiologicalSignals: null,
    minMappingValue: null,
    updatedBefore: null,
  }
}

// Un champ de saisie vidé vaut '' : ici, et seulement ici, il redevient « pas de filtre ».
export function cleanCriteria(criteria: BodySearchCriteria): BodySearchCriteria {
  const number = (value: number | null | string) => typeof value === 'number' && Number.isFinite(value) ? value : null
  const text = (value: string | null) => value?.trim() || null
  const range = (value: ValueRange): ValueRange => ({ min: number(value.min), max: number(value.max) })
  return {
    origin: text(criteria.origin),
    destination: text(criteria.destination),
    radius: number(criteria.radius) ?? 0,
    subtypes: [...criteria.subtypes],
    atmospheres: [...criteria.atmospheres],
    volcanismTypes: [...criteria.volcanismTypes],
    temperature: range(criteria.temperature),
    gravity: range(criteria.gravity),
    distanceToArrival: range(criteria.distanceToArrival),
    pressure: range(criteria.pressure),
    minBiologicalSignals: number(criteria.minBiologicalSignals),
    minMappingValue: number(criteria.minMappingValue),
    updatedBefore: text(criteria.updatedBefore),
  }
}

// Mêmes critères, sans compter le départ ni l'arrivée : une recherche système ne les garde pas.
export function sameFilters(a: BodySearchCriteria, b: BodySearchCriteria): boolean {
  const filters = (criteria: BodySearchCriteria) => JSON.stringify({ ...cleanCriteria(criteria), origin: null, destination: null })
  return filters(a) === filters(b)
}

// Derniers critères utilisés sur ce poste ; null s'il n'y en a pas ou s'ils sont illisibles.
export function readStoredCriteria(): BodySearchCriteria | null {
  try {
    const saved = JSON.parse(localStorage.getItem(STORAGE_KEY) ?? 'null') as BodySearchCriteria | null
    return saved ? cleanCriteria({ ...emptyCriteria(), ...saved }) : null
  } catch {
    return null
  }
}

export function storeCriteria(criteria: BodySearchCriteria): void {
  localStorage.setItem(STORAGE_KEY, JSON.stringify(cleanCriteria(criteria)))
}

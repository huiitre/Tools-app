import type { BodySearchCriteria } from '../types/search.types'
import { cleanNumber, cleanRange, cleanText, sameWithoutEndpoints } from './criteriaFields'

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

export function cleanCriteria(criteria: BodySearchCriteria): BodySearchCriteria {
  return {
    origin: cleanText(criteria.origin),
    destination: cleanText(criteria.destination),
    radius: cleanNumber(criteria.radius) ?? 0,
    subtypes: [...criteria.subtypes],
    atmospheres: [...criteria.atmospheres],
    volcanismTypes: [...criteria.volcanismTypes],
    temperature: cleanRange(criteria.temperature),
    gravity: cleanRange(criteria.gravity),
    distanceToArrival: cleanRange(criteria.distanceToArrival),
    pressure: cleanRange(criteria.pressure),
    minBiologicalSignals: cleanNumber(criteria.minBiologicalSignals),
    minMappingValue: cleanNumber(criteria.minMappingValue),
    updatedBefore: cleanText(criteria.updatedBefore),
  }
}

export function sameFilters(a: BodySearchCriteria, b: BodySearchCriteria): boolean {
  return sameWithoutEndpoints(cleanCriteria(a), cleanCriteria(b))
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

import type { SystemSearchCriteria } from '../types/search.types'
import { cleanNumber, cleanRange, cleanText, sameWithoutEndpoints } from './criteriaFields'

const STORAGE_KEY = 'elite_system_search'

export function emptySystemCriteria(): SystemSearchCriteria {
  return {
    origin: null,
    destination: null,
    radius: 100,
    allegiances: [],
    factionStates: [],
    governments: [],
    economies: [],
    securities: [],
    population: { min: null, max: null },
    maxAgeDays: null,
  }
}

export function cleanSystemCriteria(criteria: SystemSearchCriteria): SystemSearchCriteria {
  return {
    origin: cleanText(criteria.origin),
    destination: cleanText(criteria.destination),
    radius: cleanNumber(criteria.radius) ?? 0,
    allegiances: [...criteria.allegiances],
    factionStates: [...criteria.factionStates],
    governments: [...criteria.governments],
    economies: [...criteria.economies],
    securities: [...criteria.securities],
    population: cleanRange(criteria.population),
    maxAgeDays: cleanNumber(criteria.maxAgeDays),
  }
}

export function sameSystemFilters(a: SystemSearchCriteria, b: SystemSearchCriteria): boolean {
  return sameWithoutEndpoints(cleanSystemCriteria(a), cleanSystemCriteria(b))
}

// Derniers critères utilisés sur ce poste ; null s'il n'y en a pas ou s'ils sont illisibles.
export function readStoredSystemCriteria(): SystemSearchCriteria | null {
  try {
    const saved = JSON.parse(localStorage.getItem(STORAGE_KEY) ?? 'null') as SystemSearchCriteria | null
    return saved ? cleanSystemCriteria({ ...emptySystemCriteria(), ...saved }) : null
  } catch {
    return null
  }
}

export function storeSystemCriteria(criteria: SystemSearchCriteria): void {
  localStorage.setItem(STORAGE_KEY, JSON.stringify(cleanSystemCriteria(criteria)))
}

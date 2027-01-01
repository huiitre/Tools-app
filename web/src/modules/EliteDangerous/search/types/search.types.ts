export interface ValueRange {
  min: number | null
  max: number | null
}

// Ce qui est cherché : corps célestes ou systèmes.
export type SearchType = 'BODIES' | 'SYSTEMS'

// Critères communs à toutes les recherches. Liste vide ou valeur nulle : pas de filtre. Départ vide : position du commandant.
export interface SearchCriteria {
  origin: string | null
  destination: string | null
  // Années-lumière autour du départ, ou autour de la ligne droite quand il y a une arrivée.
  radius: number
}

export interface BodySearchCriteria extends SearchCriteria {
  subtypes: string[]
  atmospheres: string[]
  volcanismTypes: string[]
  temperature: ValueRange
  gravity: ValueRange
  distanceToArrival: ValueRange
  pressure: ValueRange
  minBiologicalSignals: number | null
  minMappingValue: number | null
  // Date ISO, sans heure.
  updatedBefore: string | null
}

// Allégeance, état et gouvernement : ceux de la faction qui contrôle le système.
export interface SystemSearchCriteria extends SearchCriteria {
  allegiances: string[]
  factionStates: string[]
  governments: string[]
  economies: string[]
  securities: string[]
  population: ValueRange
  // Ancienneté du relevé, en jours.
  maxAgeDays: number | null
}

export interface SavedSearch {
  id: number
  // Recherche système seulement : nom fixe, utilisé par les boutons du site.
  code: string | null
  name: string
  type: SearchType
  // Sa forme complète dépend du type.
  criteria: SearchCriteria
}

export interface GalaxyPosition {
  x: number
  y: number
  z: number
}

export interface FoundBody {
  bodyId: number
  name: string
  subtype: string
  atmosphere: string | null
  volcanism: string | null
  gravity: number | null
  temperature: number | null
  pressure: number | null
  distanceToArrival: number
  biologicalSignals: number
  scanValue: number
  mappingValue: number
  updatedAt: string | null
}

// Système d'une liste de résultats, quelle que soit la recherche.
export interface ResultSystem {
  id64: number
  name: string
  distance: number
}

export interface FoundSystem extends ResultSystem {
  bodies: FoundBody[]
}

export interface BodySearchResult {
  // Astres correspondant aux critères, même ceux qui ne sont pas rendus.
  total: number
  bodyCount: number
  systems: FoundSystem[]
}

export interface MatchingSystem extends ResultSystem {
  allegiance: string | null
  factionState: string | null
  controllingFaction: string | null
  government: string | null
  economy: string | null
  security: string | null
  population: number
  needsPermit: boolean
  updatedAt: string | null
}

export interface SystemSearchResult {
  // Systèmes correspondant aux critères, même ceux qui ne sont pas rendus.
  total: number
  systems: MatchingSystem[]
}

export interface BodyItineraryRequest {
  name: string
  source: string
  destination: string | null
  range: number
  systems: FoundSystem[]
}

// Source : départ réel de la route, le système choisi le plus proche si Spansh ne connaît pas celui demandé.
export interface CreatedItinerary {
  id: string
  source: string
}

// Trajet à calculer avec un vaisseau du commandant.
export interface TravelPlanRequest {
  commanderFid: string
  shipId: number
  source: string
  destination: string
  useNeutrons: boolean
  refuelEverywhere: boolean
  // Tonnes à bord.
  cargo: number
}

// Trajet calculé. neutrons, refuels : arrêts où surcharger et où faire le plein.
export interface TravelSummary {
  source: string
  destination: string
  jumps: number
  neutrons: number
  refuels: number
  distanceLy: number
}

export interface TravelPlanState {
  finished: boolean
  travel: TravelSummary | null
}

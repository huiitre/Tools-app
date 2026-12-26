export interface ValueRange {
  min: number | null
  max: number | null
}

// Liste vide ou valeur nulle : pas de filtre. Départ vide : position du commandant.
export interface BodySearchCriteria {
  origin: string | null
  destination: string | null
  // Années-lumière autour du départ, ou autour de la ligne droite quand il y a une arrivée.
  radius: number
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

export interface SavedSearch {
  id: number
  // Recherche système seulement : nom fixe, utilisé par les boutons du site.
  code: string | null
  name: string
  type: string
  criteria: BodySearchCriteria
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

export interface FoundSystem {
  id64: number
  name: string
  distance: number
  bodies: FoundBody[]
}

export interface BodySearchResult {
  // Astres correspondant aux critères, même ceux qui ne sont pas rendus.
  total: number
  bodyCount: number
  systems: FoundSystem[]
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

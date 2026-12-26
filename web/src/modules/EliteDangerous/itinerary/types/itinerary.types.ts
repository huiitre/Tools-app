// Ce que contient chaque étape, et donc ce qu'on en affiche.
export type ItineraryType = 'exploration' | 'exobiology' | 'travel' | 'trade' | 'engineers'

export const ITINERARY_TYPE_LABELS: Record<ItineraryType, string> = {
  exploration: 'Exploration',
  exobiology: 'Exobiologie',
  travel: 'Trajet',
  trade: 'Commerce',
  engineers: 'Ingénieurs',
}

export interface ItinerarySummary {
  id: string
  name: string
  source: string
  type: ItineraryType
  currentSystemIndex: number
  totalSystems: number
  createdAt: string
  updatedAt: string
}

export interface ItineraryLandmark {
  count: number
  subtype: string
  type: string
  value: number
}

export interface ItineraryBody {
  id64: number
  name: string
  subtype: string
  is_terraformable?: boolean
  distance_to_arrival: number
  estimated_scan_value: number
  estimated_mapping_value: number
  landmark_value?: number | null
  landmarks?: ItineraryLandmark[]
}

// Trajet : que faire en arrivant dans le système.
export interface ItineraryTravelStep {
  neutron: boolean
  refuel: boolean
  // Absent si la source ne le dit pas.
  scoopable?: boolean
}

// Quantité à 0 : non précisée (boucle commerciale), le profit est alors celui d'une tonne.
export interface ItineraryGoods {
  name: string
  amount: number
  price: number
}

export interface ItineraryTradeStep {
  station: string
  distance_to_arrival: number
  // Secondes depuis 1970 ; 0 si inconnu.
  prices_updated_at: number
  sell: ItineraryGoods[]
  buy: ItineraryGoods[]
  // Gagné en vendant ici.
  profit: number
}

// Grade à 0 : effet expérimental.
export interface ItineraryEngineerWork {
  module: string
  name: string
  grade: number
}

export interface ItineraryEngineerStep {
  name: string
  works: ItineraryEngineerWork[]
}

// Une étape : un système, avec le bloc propre au type de l'itinéraire.
export interface ItinerarySystem {
  id64: number
  name: string
  // 0 : non donné par la source (commerce, ingénieurs).
  jumps: number
  // Années-lumière depuis l'étape précédente ; absente des routes de planètes.
  distance?: number
  bodies: ItineraryBody[]
  travel?: ItineraryTravelStep
  trade?: ItineraryTradeStep
  engineer?: ItineraryEngineerStep
}

export interface ItineraryRouteData {
  result: ItinerarySystem[]
  parameters: {
    source?: string
    destination?: string
    range?: string | number
    min_value?: string | number
    radius?: string | number
    use_mapping_value?: string
  }
  job?: string
}

export interface ItineraryDetail {
  id: string
  name: string
  source: string
  type: ItineraryType
  routeData: string
  parsedRouteData?: ItineraryRouteData
  currentSystemIndex: number
  currentBodiesDone: number[]
  createdAt: string
  updatedAt: string
}

// Un itinéraire vu depuis son étape en cours.
export interface ItineraryTrackedBody {
  id64: number
  name: string
  subtype: string
  distance: number
  done: boolean
}

// Le commandant est-il sur l'étape en cours ? « unknown » : le jeu n'a pas encore donné sa position.
export type ItineraryStepLocation = 'here' | 'elsewhere' | 'unknown'

export interface ItineraryTrackedSystem {
  name: string
  location: ItineraryStepLocation
  bodies: ItineraryTrackedBody[]
  travel?: ItineraryTravelStep
  trade?: ItineraryTradeStep
  engineer?: ItineraryEngineerStep
}

export interface ItineraryTrackedNext {
  name: string
  jumps: number
  // Années-lumière depuis l'étape en cours.
  distance?: number
  travel?: ItineraryTravelStep
}

export interface ItineraryStar extends ItineraryTravelStep {
  id64: number
  name: string
}

// Reste d'un trajet après l'étape en cours.
export interface ItineraryTrackedTravel {
  stars: ItineraryStar[]
  remainingLy: number
}

export interface ItineraryTracking {
  // Suivi en cours : les sauts font avancer l'itinéraire.
  active: boolean
  stepIndex: number
  stepCount: number
  previous: string | null
  // Étape en cours, que le commandant y soit ou non ; absente quand la route est terminée.
  current: ItineraryTrackedSystem | null
  // Absent sur la dernière étape.
  next: ItineraryTrackedNext | null
  // Trajets seulement.
  travel: ItineraryTrackedTravel | null
}

// Source d'un trajet calculé par Tools : effacé à l'arrivée, contrairement à une route importée.
export const PLANNED_TRAVEL_SOURCE = 'tools'

export interface ItinerarySource {
  id: string
  label: string
  accept: string
}

export const ITINERARY_SOURCES: ItinerarySource[] = [
  { id: 'spansh', label: 'Spansh', accept: '.json' },
]

export interface ItinerarySummary {
  id: string
  name: string
  source: string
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

export interface ItinerarySystem {
  id64: number
  name: string
  jumps: number
  bodies: ItineraryBody[]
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
}

export interface ItineraryTrackedNext {
  name: string
  jumps: number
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
}

export interface ItinerarySource {
  id: string
  label: string
  accept: string
}

export const ITINERARY_SOURCES: ItinerarySource[] = [
  { id: 'spansh', label: 'Spansh', accept: '.json' },
]
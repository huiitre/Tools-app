import { clientCore } from '@/services/axiosInstance'
import type {
  BodyItineraryRequest, BodySearchCriteria, BodySearchResult, CreatedItinerary, GalaxyPosition, SavedSearch, TravelPlanRequest, TravelPlanState,
} from '../types/search.types'

const BASE = '/elite-dangerous/searches'
const SYSTEM = `${BASE}/system`

export const fetchSearches = () => clientCore.get<SavedSearch[]>(BASE)

export const saveSearch = (name: string, criteria: BodySearchCriteria) => clientCore.post<SavedSearch>(BASE, { name, criteria })
export const updateSearch = (id: number, name: string, criteria: BodySearchCriteria) => clientCore.put<SavedSearch>(`${BASE}/${id}`, { name, criteria })
export const deleteSearch = (id: number) => clientCore.delete(`${BASE}/${id}`)

// Recherches système : modérateur du module.
export const saveSystemSearch = (name: string, criteria: BodySearchCriteria) => clientCore.post<SavedSearch>(SYSTEM, { name, criteria })
export const updateSystemSearch = (id: number, name: string, criteria: BodySearchCriteria) => clientCore.put<SavedSearch>(`${SYSTEM}/${id}`, { name, criteria })
export const deleteSystemSearch = (id: number) => clientCore.delete(`${SYSTEM}/${id}`)

// Vide sous 3 caractères ou si Spansh ne répond pas.
export const fetchSystemNames = (start: string, signal: AbortSignal) =>
  clientCore.get<string[]>(`${BASE}/system-names`, { params: { q: start }, signal })

export const searchBodies = (criteria: BodySearchCriteria, originPosition: GalaxyPosition | null) =>
  clientCore.post<BodySearchResult>(`${BASE}/bodies`, { criteria, originPosition })

export const createBodyItinerary = (request: BodyItineraryRequest) =>
  clientCore.post<CreatedItinerary>(`${BASE}/bodies/itinerary`, request)

// Le calcul d'un trajet se lance, puis se relit jusqu'à être terminé.
export const startTravelPlan = (request: TravelPlanRequest) => clientCore.post<{ jobId: string }>(`${BASE}/travel`, request)
export const fetchTravelPlan = (jobId: string) => clientCore.get<TravelPlanState>(`${BASE}/travel/${jobId}`)
export const createTravelItinerary = (jobId: string) => clientCore.post<CreatedItinerary>(`${BASE}/travel/${jobId}/itinerary`)

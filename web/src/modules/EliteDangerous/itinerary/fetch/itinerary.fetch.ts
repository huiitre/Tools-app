import { clientCore } from '@/services/axiosInstance'
import type { ItineraryDetail, ItinerarySummary } from '../types/itinerary.types'

const BASE = '/elite-dangerous/itineraries'

export const fetchItineraries = () =>
  clientCore.get<ItinerarySummary[]>(BASE)

export const fetchItinerary = (id: string) =>
  clientCore.get<ItineraryDetail>(`${BASE}/${id}`)

// Un fichier peut créer plusieurs itinéraires (boucles commerciales).
export const importItinerary = (formData: FormData) =>
  clientCore.post<{ ids: string[] }>(BASE, formData, {
    headers: { 'Content-Type': 'multipart/form-data' },
  })

export const updateProgress = (id: string, currentSystemIndex: number, currentBodiesDone: number[]) =>
  clientCore.patch(`${BASE}/${id}/progress`, { currentSystemIndex, currentBodiesDone })

export const renameItinerary = (id: string, name: string) =>
  clientCore.patch(`${BASE}/${id}/name`, { name })

export const exportItinerary = (id: string) =>
  clientCore.get(`${BASE}/${id}/export`, { responseType: 'blob' })

export const deleteItinerary = (id: string) =>
  clientCore.delete(`${BASE}/${id}`)
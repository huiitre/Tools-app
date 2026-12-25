import { clientCore } from '@/services/axiosInstance'
import type { CarrierObservation, CarrierRouteStep, FleetCarrier, FleetCarrierSettings, PlannedCarrierRoute } from '../types/fleetCarrier.types'

const BASE = '/elite-dangerous/fleet-carriers'

export const fetchFleetCarriers = () =>
  clientCore.get<FleetCarrier[]>(BASE)

export const recordFleetCarrier = (commanderFid: string, commanderName: string, observation: CarrierObservation) =>
  clientCore.put<FleetCarrier>(`${BASE}/state`, { commanderFid, commanderName, ...observation })

export const importCarrierRoute = (id: number, file: File) => {
  const formData = new FormData()
  formData.append('file', file)
  return clientCore.put<FleetCarrier>(`${BASE}/${id}/route`, formData, { headers: { 'Content-Type': 'multipart/form-data' } })
}

// source null : position du carrier. Destinations dans l'ordre du voyage.
export const planCarrierRoute = (id: number, source: string | null, destinations: string[]) =>
  clientCore.post<PlannedCarrierRoute>(`${BASE}/${id}/route/plan`, { source, destinations })

export const followPlannedCarrierRoute = (id: number, steps: CarrierRouteStep[]) =>
  clientCore.put<FleetCarrier>(`${BASE}/${id}/route/planned`, { steps })

export const abandonCarrierRoute = (id: number) =>
  clientCore.delete(`${BASE}/${id}/route`)

export const fetchFleetCarrierSettings = () =>
  clientCore.get<FleetCarrierSettings>(`${BASE}/settings`)

export const updateFleetCarrierSettings = (settings: FleetCarrierSettings) =>
  clientCore.put(`${BASE}/settings`, settings)

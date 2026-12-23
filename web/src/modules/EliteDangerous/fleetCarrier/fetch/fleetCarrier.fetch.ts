import { clientCore } from '@/services/axiosInstance'
import type { CarrierObservation, FleetCarrier, FleetCarrierSettings } from '../types/fleetCarrier.types'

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

export const abandonCarrierRoute = (id: number) =>
  clientCore.delete(`${BASE}/${id}/route`)

export const fetchFleetCarrierSettings = () =>
  clientCore.get<FleetCarrierSettings>(`${BASE}/settings`)

export const updateFleetCarrierSettings = (settings: FleetCarrierSettings) =>
  clientCore.put(`${BASE}/settings`, settings)

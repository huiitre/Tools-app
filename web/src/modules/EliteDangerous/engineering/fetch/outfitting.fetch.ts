import { clientCore } from '@/services/axiosInstance'
import type { StarSystem } from '@/modules/EliteDangerous/navigation/types/navigation.types'
import type { BuildModule, BuildSheet, FittedModule, ModuleSellers, NewShipBuild, ShipBuild, ShipOffer } from '../types/outfitting.types'

const BASE = '/elite-dangerous/outfitting'

export const fetchShipOffers = () =>
  clientCore.get<ShipOffer[]>(`${BASE}/ships`)

export const fetchStockShip = (symbol: string) =>
  clientCore.get<BuildSheet>(`${BASE}/ships/${symbol}`)

export const fetchFleetShip = (commanderFid: string, shipId: number) =>
  clientCore.get<BuildSheet>(`${BASE}/commanders/${commanderFid}/ships/${shipId}`)

export const fetchSlotModules = (symbol: string, slot: string) =>
  clientCore.get<FittedModule[]>(`${BASE}/ships/${symbol}/slots/${slot}/modules`)

export const evaluateBuild = (ship: string, modules: BuildModule[]) =>
  clientCore.post<BuildSheet>(`${BASE}/evaluate`, { ship, modules })

// refresh : redemande à Spansh sans lire la réponse gardée par l'API.
export const fetchModuleSellers = (modules: string[], { x, y, z }: StarSystem, refresh: boolean) =>
  clientCore.post<ModuleSellers>(`${BASE}/module-sellers`, { modules, x, y, z, refresh })

export const fetchShipBuilds = () =>
  clientCore.get<ShipBuild[]>(`${BASE}/builds`)

export const addShipBuild = (build: NewShipBuild) =>
  clientCore.post<ShipBuild>(`${BASE}/builds`, build)

export const updateShipBuild = (buildId: number, name: string, modules: BuildModule[]) =>
  clientCore.put<ShipBuild>(`${BASE}/builds/${buildId}`, { name, modules })

export const deleteShipBuild = (buildId: number) =>
  clientCore.delete<void>(`${BASE}/builds/${buildId}`)

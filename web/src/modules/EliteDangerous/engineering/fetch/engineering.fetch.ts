import { clientCore } from '@/services/axiosInstance'
import type {
  Blueprint, CommanderEngineering, EngineeringFleet, EngineeringObservation, NewWishlistLine, ShoppingList,
  WishlistChange, WishlistLine,
} from '../types/engineering.types'

const BASE = '/elite-dangerous/engineering'

export const fetchEngineeringStates = () =>
  clientCore.get<CommanderEngineering[]>(`${BASE}/states`)

export const recordEngineeringState = (commanderFid: string, commanderName: string, observation: EngineeringObservation) =>
  clientCore.put<CommanderEngineering>(`${BASE}/state`, { commanderFid, commanderName, ...observation })

export const fetchEngineeringFleet = () =>
  clientCore.get<EngineeringFleet[]>(`${BASE}/fleet`)

export const fetchShipBlueprints = () =>
  clientCore.get<Blueprint[]>(`${BASE}/blueprints`)

export const fetchWishlist = () =>
  clientCore.get<WishlistLine[]>(`${BASE}/wishlist`)

export const addWishlistLine = (line: NewWishlistLine) =>
  clientCore.post<WishlistLine>(`${BASE}/wishlist`, line)

export const updateWishlistLine = (lineId: number, change: WishlistChange) =>
  clientCore.put<WishlistLine>(`${BASE}/wishlist/${lineId}`, change)

// shipId null : toute la wishlist.
export const fetchShoppingLists = (shipId: number | null) =>
  clientCore.get<ShoppingList[]>(`${BASE}/shopping-list`, { params: shipId === null ? {} : { shipId } })

export const removeWishlistLine = (lineId: number) =>
  clientCore.delete<void>(`${BASE}/wishlist/${lineId}`)

import { clientCore } from '@/services/axiosInstance'
import type {
  Blueprint, CommanderEngineering, CraftRecipe, CraftWish, EngineerPlan, EngineeringFleet, EngineeringObservation, NearestTrader, NewWishlistLine, ShoppingList, StoredItem,
  WishlistChange, WishlistLine,
} from '../types/engineering.types'

const BASE = '/elite-dangerous/engineering'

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

export const fetchCrafts = () =>
  clientCore.get<CraftRecipe[]>(`${BASE}/crafts`)

export const fetchStoredItems = () =>
  clientCore.get<StoredItem[]>(`${BASE}/items`)

export const fetchCraftWishes = () =>
  clientCore.get<CraftWish[]>(`${BASE}/craft-wishes`)

// quantity 0 : retire la recette.
export const saveCraftWish = (wish: CraftWish) =>
  clientCore.put<void>(`${BASE}/craft-wishes`, wish)

// Position qui ordonne les visites ; null : Sol.
export const fetchEngineerPlans = (from: { x: number; y: number; z: number } | null) =>
  clientCore.get<EngineerPlan[]>(`${BASE}/engineer-plans`, { params: from ? { x: from.x, y: from.y, z: from.z } : {} })

// Seulement pour les familles qui ont un échange à faire.
export const fetchNearestTraders = (from: { x: number; y: number; z: number }) =>
  clientCore.get<NearestTrader[]>(`${BASE}/nearest-traders`, { params: { x: from.x, y: from.y, z: from.z } })

// Sans vaisseau ni projet : toute la wishlist.
export const fetchShoppingLists = (shipId: number | null, buildId: number | null) =>
  clientCore.get<ShoppingList[]>(`${BASE}/shopping-list`, { params: { shipId, buildId } })

export const removeWishlistLine = (lineId: number) =>
  clientCore.delete<void>(`${BASE}/wishlist/${lineId}`)

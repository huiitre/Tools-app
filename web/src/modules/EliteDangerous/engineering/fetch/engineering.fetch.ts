import { clientCore } from '@/services/axiosInstance'
import type {
  AutomaticRollsQuery, Blueprint, CraftRecipe, CraftWish, EngineerPlan, NearestTrader, NewWishlistLine, ShoppingFilter, ShoppingList, WishlistChange, WishlistLine,
} from '../types/engineering.types'

const BASE = '/elite-dangerous/engineering'

export const fetchShipBlueprints = () =>
  clientCore.get<Blueprint[]>(`${BASE}/blueprints`)

export const fetchWishlist = () =>
  clientCore.get<WishlistLine[]>(`${BASE}/wishlist`)

export const addWishlistLine = (line: NewWishlistLine) =>
  clientCore.post<WishlistLine>(`${BASE}/wishlist`, line)

export const updateWishlistLine = (lineId: number, change: WishlistChange) =>
  clientCore.put<WishlistLine>(`${BASE}/wishlist/${lineId}`, change)

// Essais qu'aurait la ligne en automatique, sans rien enregistrer.
export const fetchAutomaticRolls = (lineId: number, query: AutomaticRollsQuery) =>
  clientCore.post<number[]>(`${BASE}/wishlist/${lineId}/automatic-rolls`, query)

export const fetchCrafts = () =>
  clientCore.get<CraftRecipe[]>(`${BASE}/crafts`)

export const fetchCraftWishes = () =>
  clientCore.get<CraftWish[]>(`${BASE}/craft-wishes`)

// quantity 0 : retire la recette.
export const saveCraftWish = (wish: CraftWish) =>
  clientCore.put<void>(`${BASE}/craft-wishes`, wish)

// from : position qui ordonne les visites, null pour Sol. Sans vaisseau ni projet : toute la wishlist.
export const fetchEngineerPlans = (from: { x: number; y: number; z: number } | null, filter: ShoppingFilter = { shipId: null, buildId: null }) =>
  clientCore.get<EngineerPlan[]>(`${BASE}/engineer-plans`, { params: { ...(from ? { x: from.x, y: from.y, z: from.z } : {}), ...filter } })

// Seulement pour les familles qui ont un échange à faire.
export const fetchNearestTraders = (from: { x: number; y: number; z: number }) =>
  clientCore.get<NearestTrader[]>(`${BASE}/nearest-traders`, { params: { x: from.x, y: from.y, z: from.z } })

// Sans vaisseau ni projet : toute la wishlist.
export const fetchShoppingLists = (shipId: number | null, buildId: number | null) =>
  clientCore.get<ShoppingList[]>(`${BASE}/shopping-list`, { params: { shipId, buildId } })

export const removeWishlistLine = (lineId: number) =>
  clientCore.delete<void>(`${BASE}/wishlist/${lineId}`)

import { clientCore } from '@/services/axiosInstance'
import type { ItemCatalogEntry } from '../types/items.types'

export async function fetchItems(): Promise<ItemCatalogEntry[]> {
  const { data } = await clientCore.get<ItemCatalogEntry[]>('/palworld/items')
  return data
}

import { clientCore } from '@/services/axiosInstance'
import type { PalworldTierListsBySource } from '../types/palworldTierList.types'

export async function fetchPalworldTierLists(): Promise<PalworldTierListsBySource> {
  const { data } = await clientCore.get<PalworldTierListsBySource>('/palworld/tierlist')
  return data
}

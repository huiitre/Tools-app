import { clientCore } from '@/services/axiosInstance'
import type { Merchant } from '../types/shop.types'

export async function fetchMerchants(): Promise<Merchant[]> {
  const { data } = await clientCore.get<Merchant[]>('/palworld/shop/merchants')
  return data
}

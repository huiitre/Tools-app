import { clientCore } from '@/services/axiosInstance'

export interface FrenchName {
  symbol: string
  name: string
}

export const learnFrenchNames = (names: FrenchName[]) =>
  clientCore.put<{ learned: number }>('/elite-dangerous/french-names', { names })

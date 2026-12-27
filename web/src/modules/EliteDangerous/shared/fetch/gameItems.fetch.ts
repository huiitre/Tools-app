import { clientCore } from '@/services/axiosInstance'
import type { GameItem } from '../types/stock.types'

export const fetchGameItems = () =>
  clientCore.get<GameItem[]>('/elite-dangerous/engineering/items')

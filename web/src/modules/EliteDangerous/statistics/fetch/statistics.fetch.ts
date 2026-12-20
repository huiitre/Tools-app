import { clientCore } from '@/services/axiosInstance'
import type { ExobioHistory } from '../types/statistics.types'

export const fetchExobioHistory = (from: Date, to: Date) =>
  clientCore.get<ExobioHistory>('/elite-dangerous/exobiology/history', {
    params: { from: from.toISOString(), to: to.toISOString() },
  })

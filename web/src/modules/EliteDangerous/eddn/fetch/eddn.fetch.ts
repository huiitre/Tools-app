import { clientCore } from '@/services/axiosInstance'
import type { EddnActivity } from '../types/eddn.types'

export const fetchEddnActivity = () =>
  clientCore.get<EddnActivity>('/elite-dangerous/eddn/activity')

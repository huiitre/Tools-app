import { clientCore } from '@/services/axiosInstance'
import type { Commander, ExobioDeathRecord, ExobioSaleRecord, ExobioSampleRecord } from '../types/exobiology.types'

const BASE = '/elite-dangerous/exobiology'

export const recordSamples = (commander: Commander, items: ExobioSampleRecord[]) =>
  clientCore.post<{ inserted: number }>(`${BASE}/samples`, { commander, items })

export const recordSales = (commander: Commander, items: ExobioSaleRecord[]) =>
  clientCore.post<{ inserted: number }>(`${BASE}/sales`, { commander, items })

export const recordDeaths = (commander: Commander, items: ExobioDeathRecord[]) =>
  clientCore.post<{ inserted: number }>(`${BASE}/deaths`, { commander, items })

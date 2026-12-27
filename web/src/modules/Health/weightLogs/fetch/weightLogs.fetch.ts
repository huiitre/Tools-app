//* Pesées de l'utilisateur, servies par l'API Core. Les écritures répondent sans corps.
import { clientCore } from '@/services/axiosInstance'
import type { WeightLog, WeightLogInput } from '../types/weightLogs.types'

// De la plus récente à la plus ancienne.
export async function fetchWeightLogs(): Promise<WeightLog[]> {
  const { data } = await clientCore.get<WeightLog[]>('/weight-logs')
  return data
}

export async function createWeightLog(input: WeightLogInput): Promise<void> {
  await clientCore.post('/weight-logs', input)
}

export async function updateWeightLog(weightLogId: number, input: WeightLogInput): Promise<void> {
  // L'API ignore un champ null : l'effacement se demande explicitement.
  await clientCore.patch(`/weight-logs/${weightLogId}`, { ...input, clearWaist: input.waistCm === null })
}

export async function deleteWeightLog(weightLogId: number): Promise<void> {
  await clientCore.delete(`/weight-logs/${weightLogId}`)
}

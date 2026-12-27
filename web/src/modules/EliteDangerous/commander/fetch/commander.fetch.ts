import { clientCore } from '@/services/axiosInstance'
import type { CommanderObservation, CommanderProfile } from '../types/commander.types'

// L'API range encore l'état du commandant sous « engineering ».
const BASE = '/elite-dangerous/engineering'

export const recordCommanderState = (commanderFid: string, commanderName: string, observation: CommanderObservation) =>
  clientCore.put<void>(`${BASE}/state`, { commanderFid, commanderName, ...observation })

// Le commandant le plus récemment mis à jour d'abord.
export const fetchCommanderProfiles = () =>
  clientCore.get<CommanderProfile[]>(`${BASE}/fleet`)

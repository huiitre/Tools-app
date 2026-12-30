import { clientCore } from '@/services/axiosInstance'
import type { StarSystem } from '@/modules/EliteDangerous/navigation/types/navigation.types'
import type { BodyFootfall, KnownSystem } from '../types/system.types'

const BASE = '/elite-dangerous/systems'

// null : aucune base ne connaît d'astre dans ce système (204).
export async function fetchKnownBodies(id64: number): Promise<KnownSystem | null> {
  const response = await clientCore.get<KnownSystem | ''>(`${BASE}/${id64}/bodies`)
  return response.status === 204 || !response.data ? null : response.data
}

// 6 astres au plus, dans l'ordre de priorité.
export async function fetchFootfall(id64: number, bodyIds: number[]): Promise<BodyFootfall[]> {
  const response = await clientCore.get<BodyFootfall[]>(`${BASE}/${id64}/footfall`, { params: { bodyIds: bodyIds.join(',') } })
  return response.data
}

// Null si aucun n'est trouvé. distance : en al depuis la position.
export async function fetchNearestInhabitedSystem({ x, y, z }: StarSystem): Promise<{ name: string; distance: number } | null> {
  const response = await clientCore.get<{ name: string; distance: number } | ''>(`${BASE}/nearest-inhabited`, { params: { x, y, z } })
  return response.data || null
}

import type { SystemBody } from '@/modules/EliteDangerous/system/types/system.types'
import { planetK, planetValue, starValue } from '@/modules/EliteDangerous/exploration/utils/cartographicValue'

// Ce qu'Universal Cartographics paiera pour l'astre : après DSS pour une planète (efficace, Odyssey), scan pour une étoile.
// null tant que l'astre n'est pas scanné.
export function bodyValueAfterMapping(body: SystemBody): number | null {
  if (!body.details || !body.type) return null
  const firstDiscoverer = body.wasDiscovered === false
  if (body.kind === 'star') return starValue(body.type, body.details.stellarMass ?? 1, firstDiscoverer)
  if (body.kind !== 'planet') return null
  const k = planetK(body.type, body.terraformable)
  return planetValue(k, body.details.massEm ?? 0, { firstDiscoverer, mapped: true, firstMapped: body.wasMapped === false, efficient: true, odyssey: true })
}

// Personne n'a encore cartographié cette planète : le DSS paie le bonus de premier cartographe.
export function firstMappingPossible(body: SystemBody): boolean {
  return body.kind === 'planet' && body.wasMapped === false
}

import type { R2rExpeditionDetail, R2rSystem } from '../types/r2r.types'

// Systèmes suivis d'une expédition : ceux sans corps (départ d'une route touristique) n'en font pas partie.
export function routeSystems(expedition: R2rExpeditionDetail): R2rSystem[] {
  return (expedition.parsedRouteData?.result ?? []).filter(s => s.bodies?.length > 0)
}

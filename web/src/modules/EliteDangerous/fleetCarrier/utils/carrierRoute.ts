import type { StarSystem } from '@/modules/EliteDangerous/navigation/types/navigation.types'
import type { CarrierPosition, CarrierRoute, CarrierRouteStepView } from '../types/fleetCarrier.types'

export function nextCarrierStep(route: CarrierRoute | null): CarrierRouteStepView | null {
  return route?.steps[route.currentIndex + 1] ?? null
}

// Distance à vol d'oiseau, null si l'une des deux positions est inconnue.
export function distanceToCarrier(position: CarrierPosition | null, commander: StarSystem | null): number | null {
  if (!position || position.x === null || position.y === null || position.z === null || !commander) return null
  return Math.hypot(position.x - commander.x, position.y - commander.y, position.z - commander.z)
}

export function formatLy(distance: number): string {
  return `${distance.toLocaleString('fr-FR', { maximumFractionDigits: 1 })} al`
}

export function formatTonnes(tonnes: number): string {
  return `${tonnes.toLocaleString('fr-FR')} t`
}

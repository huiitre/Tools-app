import type { FleetCarrier } from '@/modules/EliteDangerous/fleetCarrier/types/fleetCarrier.types'
import { nextCarrierStep } from '@/modules/EliteDangerous/fleetCarrier/utils/carrierRoute'

export interface MapPlace {
  name: string
  x: number
  z: number
}

export interface MapCarrierStep extends MapPlace {
  // Étape déjà passée par le carrier.
  done: boolean
}

// Ce que la carte montre du fleet carrier : où il est, sa route et son prochain système.
export interface MapCarrier {
  position: MapPlace | null
  route: MapCarrierStep[]
  next: MapPlace | null
}

export function mapCarrierOf(carrier: FleetCarrier): MapCarrier {
  const { position, route } = carrier
  const next = nextCarrierStep(route)?.step ?? null
  return {
    position: position && position.x !== null && position.z !== null ? { name: position.systemName, x: position.x, z: position.z } : null,
    route: (route?.steps ?? []).map(({ step }, index) => ({ name: step.systemName, x: step.x, z: step.z, done: index < (route?.currentIndex ?? 0) })),
    next: next ? { name: next.systemName, x: next.x, z: next.z } : null,
  }
}

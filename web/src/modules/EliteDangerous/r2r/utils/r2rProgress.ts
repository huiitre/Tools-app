import type { StarSystem } from '@/modules/EliteDangerous/shared/navigation/navigation.types'
import type { R2rStepLocation, R2rSystem, R2rTracking } from '../types/r2r.types'

// Étape en cours après une arrivée dans un système : seule l'arrivée sur l'étape suivante termine celle en cours.
// Quitter l'étape pour un détour, ou traverser une étape plus lointaine, ne change rien.
export function stepAfterArrival(systems: R2rSystem[], stepIndex: number, arrivedSystemId: number): number {
  return systems[stepIndex + 1]?.id64 === arrivedSystemId ? stepIndex + 1 : stepIndex
}

function locationFrom(step: R2rSystem, here: StarSystem | null): R2rStepLocation {
  if (!here) return 'unknown'
  return here.id64 === step.id64 ? 'here' : 'elsewhere'
}

// Itinéraire autour de l'étape en cours. La position en jeu dit seulement si le commandant s'y trouve.
export function trackingFrom(
  systems: R2rSystem[],
  stepIndex: number,
  bodiesDone: number[],
  here: StarSystem | null,
  active: boolean,
): R2rTracking {
  const step = systems[stepIndex]
  const next = systems[stepIndex + 1]

  return {
    active,
    stepIndex,
    stepCount: systems.length,
    previous: systems[stepIndex - 1]?.name ?? null,
    current: step ? {
      name: step.name,
      location: locationFrom(step, here),
      bodies: step.bodies.map(body => ({
        id64: body.id64,
        name: body.name,
        subtype: body.subtype,
        distance: body.distance_to_arrival,
        done: bodiesDone.includes(body.id64),
      })),
    } : null,
    next: next ? { name: next.name, jumps: next.jumps } : null,
  }
}

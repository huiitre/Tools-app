import type { StarSystem } from '@/modules/EliteDangerous/navigation/types/navigation.types'
import type { ItineraryStepLocation, ItinerarySystem, ItineraryTracking } from '../types/itinerary.types'

// Étape en cours après une arrivée dans un système : seule l'arrivée sur l'étape suivante termine celle en cours.
// Quitter l'étape pour un détour, ou traverser une étape plus lointaine, ne change rien.
export function stepAfterArrival(systems: ItinerarySystem[], stepIndex: number, arrivedSystemId: number): number {
  return systems[stepIndex + 1]?.id64 === arrivedSystemId ? stepIndex + 1 : stepIndex
}

function locationFrom(step: ItinerarySystem, here: StarSystem | null): ItineraryStepLocation {
  if (!here) return 'unknown'
  return here.id64 === step.id64 ? 'here' : 'elsewhere'
}

// Itinéraire autour de l'étape en cours. La position en jeu dit seulement si le commandant s'y trouve.
export function trackingFrom(
  systems: ItinerarySystem[],
  stepIndex: number,
  bodiesDone: number[],
  here: StarSystem | null,
  active: boolean,
): ItineraryTracking {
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
      travel: step.travel,
      trade: step.trade,
      engineer: step.engineer,
    } : null,
    next: next ? { name: next.name, jumps: next.jumps, travel: next.travel } : null,
  }
}

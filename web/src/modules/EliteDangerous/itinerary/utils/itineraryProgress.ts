import type { StarSystem } from '@/modules/EliteDangerous/navigation/types/navigation.types'
import type { ItineraryStepLocation, ItinerarySystem, ItineraryTrackedTravel, ItineraryTracking } from '../types/itinerary.types'

const STARS_SHOWN = 10

// Étape en cours après une arrivée dans un système : seule l'arrivée sur l'étape suivante termine celle en cours.
// Quitter l'étape pour un détour, ou traverser une étape plus lointaine, ne change rien.
export function stepAfterArrival(systems: ItinerarySystem[], stepIndex: number, arrivedSystemId: number): number {
  return systems[stepIndex + 1]?.id64 === arrivedSystemId ? stepIndex + 1 : stepIndex
}

function locationFrom(step: ItinerarySystem, here: StarSystem | null): ItineraryStepLocation {
  if (!here) return 'unknown'
  return here.id64 === step.id64 ? 'here' : 'elsewhere'
}

// Prochaines étoiles d'un trajet et distance qui reste à parcourir ; null pour les autres itinéraires.
function travelFrom(systems: ItinerarySystem[], stepIndex: number): ItineraryTrackedTravel | null {
  if (!systems[0]?.travel) return null
  const ahead = systems.slice(stepIndex + 1)
  return {
    stars: ahead.slice(0, STARS_SHOWN).map(system => ({
      id64: system.id64,
      name: system.name,
      neutron: system.travel?.neutron ?? false,
      refuel: system.travel?.refuel ?? false,
      scoopable: system.travel?.scoopable,
    })),
    remainingLy: ahead.reduce((total, system) => total + (system.distance ?? 0), 0),
  }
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
    next: next ? { name: next.name, jumps: next.jumps, distance: next.distance, travel: next.travel } : null,
    travel: travelFrom(systems, stepIndex),
  }
}

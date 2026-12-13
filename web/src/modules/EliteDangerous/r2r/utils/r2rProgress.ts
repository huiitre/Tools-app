import type { StarSystem } from '@/modules/EliteDangerous/shared/navigation/navigation.types'
import type { R2rSystem, R2rTrackedSystem, R2rTracking } from '../types/r2r.types'

// Étape en cours après une arrivée dans un système :
// - quitter l'étape en cours la termine, même si toutes ses planètes ne sont pas cochées ;
// - arriver sur une étape plus loin termine celles d'avant ;
// - un système hors itinéraire ou une étape déjà faite ne change rien.
export function stepAfterArrival(
  systems: R2rSystem[],
  stepIndex: number,
  leftSystemId: number | null,
  arrivedSystemId: number,
): number {
  const hasLeftStep = systems[stepIndex]?.id64 === leftSystemId && leftSystemId !== arrivedSystemId
  const nextIndex = hasLeftStep ? stepIndex + 1 : stepIndex

  for (let i = nextIndex; i < systems.length; i++) {
    if (systems[i].id64 === arrivedSystemId) return i
  }
  return nextIndex
}

// Où se trouve un système dans l'itinéraire : l'étape en cours d'abord, sinon la plus proche avant, puis après.
function positionOf(systems: R2rSystem[], stepIndex: number, systemId: number): number | null {
  for (let i = Math.min(stepIndex, systems.length - 1); i >= 0; i--) {
    if (systems[i].id64 === systemId) return i
  }
  for (let i = stepIndex + 1; i < systems.length; i++) {
    if (systems[i].id64 === systemId) return i
  }
  return null
}

function trackedSystem(
  systems: R2rSystem[],
  stepIndex: number,
  bodiesDone: number[],
  here: StarSystem,
  position: number | null,
): R2rTrackedSystem {
  if (position === null) return { name: here.name, onRoute: false, editable: false, bodies: [] }
  return {
    name: systems[position].name,
    onRoute: true,
    editable: position === stepIndex,
    bodies: systems[position].bodies.map(body => ({
      id64: body.id64,
      name: body.name,
      subtype: body.subtype,
      distance: body.distance_to_arrival,
      done: position < stepIndex || (position === stepIndex && bodiesDone.includes(body.id64)),
    })),
  }
}

// Itinéraire vu depuis la position en jeu : étape précédente, système actuel, étape suivante.
export function trackingFrom(
  systems: R2rSystem[],
  stepIndex: number,
  bodiesDone: number[],
  here: StarSystem | null,
): R2rTracking {
  const position = here ? positionOf(systems, stepIndex, here.id64) : null
  const nextIndex = position === stepIndex ? stepIndex + 1 : stepIndex
  // Le système où l'on est n'est pas aussi affiché comme précédent.
  const previousIndex = position === nextIndex - 1 ? nextIndex - 2 : nextIndex - 1
  const next = systems[nextIndex]

  return {
    stepIndex,
    stepCount: systems.length,
    previous: systems[previousIndex]?.name ?? null,
    current: here ? trackedSystem(systems, stepIndex, bodiesDone, here, position) : null,
    next: next ? { name: next.name, jumps: position === nextIndex - 1 ? next.jumps : null } : null,
  }
}

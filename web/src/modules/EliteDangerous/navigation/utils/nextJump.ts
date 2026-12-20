import type { JumpTarget } from '@/modules/EliteDangerous/navigation/types/navigation.types'
import type { NextJump, PlottedRoute, RouteStep } from '@/modules/EliteDangerous/navigation/types/plottedRoute.types'

// Classes d'étoiles où l'écope fonctionne : K, G, B, F, O, A, M.
const SCOOPABLE_CLASSES = ['K', 'G', 'B', 'F', 'O', 'A', 'M']

export function isScoopable(starClass: string): boolean {
  // Les géantes et supergéantes (« K_OrangeGiant », « M_RedSuperGiant ») écopent aussi.
  return SCOOPABLE_CLASSES.includes(starClass.split('_')[0])
}

export function describeNextJump(target: JumpTarget, route: PlottedRoute | null): NextJump {
  const steps = route?.steps ?? []
  const index = steps.findIndex(step => step.id64 === target.id64)
  // La route du fichier prime : le jeu n'indique pas toujours les sauts restants à la sélection de la cible.
  const remainingJumps = index > 0 ? steps.length - index : target.remainingJumps
  const onRoute = index > 0
  const last = steps[steps.length - 1]
  return {
    name: target.name,
    starClass: target.starClass,
    scoopable: isScoopable(target.starClass),
    remainingJumps,
    isLastJump: remainingJumps === 1,
    destination: onRoute ? last.name : null,
    destinationStarClass: onRoute ? last.starClass : null,
    // Le système courant est l'étape juste avant la cible.
    jumpLy: onRoute ? routeLength(steps.slice(index - 1, index + 1)) : null,
    remainingLy: onRoute ? routeLength(steps.slice(index - 1)) : null,
    upcoming: onRoute ? steps.slice(index + 1, steps.length - 1).slice(0, 2) : [],
    ahead: onRoute ? steps.slice(index) : [],
  }
}

function routeLength(steps: RouteStep[]): number {
  let total = 0
  for (let i = 1; i < steps.length; i++) {
    const [a, b] = [steps[i - 1], steps[i]]
    total += Math.hypot(b.x - a.x, b.y - a.y, b.z - a.z)
  }
  return total
}

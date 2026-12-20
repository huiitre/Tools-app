import type { BodyCategory, CurrentSystem, SystemBody } from '@/modules/EliteDangerous/system/types/system.types'
import type { BodyExobiology } from '@/modules/EliteDangerous/exobiology/types/exobiology.types'

// Filtre des astres, commun à la page et à l'overlay : un astre passe s'il correspond à au moins une catégorie cochée.

const NOTABLE_CLASSES = ['Earthlike body', 'Water world', 'Ammonia world']

function hasBiology(body: SystemBody, exobiology: BodyExobiology | undefined): boolean {
  if (body.biologicalSignals === 0 && body.organics.length === 0) return false
  // Pas encore scanné : rien à prédire, l'astre reste visible tant qu'on ne sait pas.
  if (!body.details) return true
  // Sans seuil de probabilité : une espèce cochée possible suffit, pour ne rien rater.
  return (exobiology?.lines.length ?? 0) > 0
}

export function bodyMatches(body: SystemBody, exobiology: BodyExobiology | undefined, categories: BodyCategory[]): boolean {
  if (categories.length === 0) return true
  if (categories.includes('bio') && hasBiology(body, exobiology)) return true
  if (categories.includes('geo') && body.geologicalSignals > 0) return true
  if (categories.includes('terraformable') && body.terraformable) return true
  if (categories.includes('notable') && body.type !== null && NOTABLE_CLASSES.includes(body.type)) return true
  return false
}

// Identifiants des astres retenus, pour l'overlay.
export function visibleBodyIds(system: CurrentSystem | null, exobiology: Record<number, BodyExobiology>, categories: BodyCategory[]): number[] {
  if (!system) return []
  return system.bodies.filter(body => bodyMatches(body, exobiology[body.bodyId], categories)).map(body => body.bodyId)
}

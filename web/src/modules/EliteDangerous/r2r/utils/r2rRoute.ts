import type { R2rExpeditionDetail, R2rStep, R2rSystem } from '../types/r2r.types'

// Systèmes suivis d'une expédition : ceux sans corps (départ d'une route touristique) n'en font pas partie.
export function routeSystems(expedition: R2rExpeditionDetail): R2rSystem[] {
  return (expedition.parsedRouteData?.result ?? []).filter(s => s.bodies?.length > 0)
}

export function currentStep(expedition: R2rExpeditionDetail): R2rStep {
  const systems = routeSystems(expedition)
  const systemIndex = expedition.currentSystemIndex
  const system = systems[systemIndex]
  return {
    systemIndex,
    systemCount: systems.length,
    system: system
      ? {
          name: system.name,
          jumps: system.jumps,
          bodies: system.bodies.map(b => ({
            id64: b.id64,
            name: b.name,
            subtype: b.subtype,
            distance: b.distance_to_arrival,
            done: expedition.currentBodiesDone.includes(b.id64),
          })),
        }
      : null,
  }
}

// Le nom d'une planète commence par celui de son système : seul le suffixe la distingue.
export function bodyShortName(systemName: string, bodyName: string): string {
  return bodyName.startsWith(systemName) ? bodyName.slice(systemName.length).trim() || bodyName : bodyName
}

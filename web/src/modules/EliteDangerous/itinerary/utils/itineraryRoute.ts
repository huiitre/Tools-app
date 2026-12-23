import type { ItineraryDetail, ItinerarySystem } from '../types/itinerary.types'

// Étapes suivies d'un itinéraire. Sur une route de planètes, un système sans planète (le départ) n'en est pas une.
export function routeSystems(itinerary: ItineraryDetail): ItinerarySystem[] {
  const systems = itinerary.parsedRouteData?.result ?? []
  const planetsOnly = itinerary.type === 'exploration' || itinerary.type === 'exobiology'
  return planetsOnly ? systems.filter(s => s.bodies?.length > 0) : systems
}

// Le nom d'une planète commence par celui de son système : seul le suffixe la distingue.
export function bodyShortName(systemName: string, bodyName: string): string {
  return bodyName.startsWith(systemName) ? bodyName.slice(systemName.length).trim() || bodyName : bodyName
}

// Texte où cherche la page : système, planètes, station et marchandises, ingénieur.
export function searchText(system: ItinerarySystem): string {
  const words = [system.name, ...system.bodies.map(body => body.name)]
  if (system.trade) words.push(system.trade.station, ...[...system.trade.sell, ...system.trade.buy].map(goods => goods.name))
  if (system.engineer) words.push(system.engineer.name, ...system.engineer.works.map(work => `${work.module} ${work.name}`))
  return words.join(' ').toLowerCase()
}

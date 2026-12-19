import type { ItineraryDetail, ItinerarySystem } from '../types/itinerary.types'

// Systèmes suivis d'un itinéraire : ceux sans corps (départ d'une route touristique) n'en font pas partie.
export function routeSystems(itinerary: ItineraryDetail): ItinerarySystem[] {
  return (itinerary.parsedRouteData?.result ?? []).filter(s => s.bodies?.length > 0)
}

// Le nom d'une planète commence par celui de son système : seul le suffixe la distingue.
export function bodyShortName(systemName: string, bodyName: string): string {
  return bodyName.startsWith(systemName) ? bodyName.slice(systemName.length).trim() || bodyName : bodyName
}

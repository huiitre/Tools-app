import type { StarRisk } from '@/modules/EliteDangerous/system/utils/starLook'
import type { ItineraryTravelStep } from '../types/itinerary.types'

// Couleur du point : les neutrons l'emportent, même dans un système où l'on peut écoper.
export function starRisk(star: ItineraryTravelStep): StarRisk | 'unknown' {
  if (star.neutron) return 'neutron'
  if (star.scoopable === undefined) return 'unknown'
  return star.scoopable ? 'ok' : 'warn'
}

// Ce qu'on trouve sur place, en mots ; vide si la source ne le dit pas.
export function starWords(star: ItineraryTravelStep): string[] {
  const words = star.neutron ? ['Neutrons'] : []
  if (star.scoopable !== undefined) words.push(star.scoopable ? 'Écopable' : 'Non écopable')
  return words
}

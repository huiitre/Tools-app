import type { StarSystem } from '@/modules/EliteDangerous/navigation/types/navigation.types'
import type { WantedItem } from '../utils/moduleSellers'

export interface StationSearch {
  items: WantedItem[]
  from: StarSystem
  fleetCarriers: boolean
}

// around : d'où part la recherche, tel que le commandant le lit. searched : les objets que le site sait chercher.
export interface SearchPage {
  url: string
  around: string
  searched: WantedItem[]
}

// Site où chercher des stations qui vendent des objets. Un nouveau site s'ajoute à SEARCH_SITES, rien d'autre ne change.
export interface SearchSite {
  name: string
  // Page du site, recherche déjà remplie. Null si le site ne connaît aucun des objets.
  open(search: StationSearch): Promise<SearchPage | null>
}

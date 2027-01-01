import { fetchNearestInhabitedSystem } from '@/modules/EliteDangerous/system/fetch/galaxy.fetch'
import { symbolsOf } from '../utils/moduleSellers'
import { inaraSearchUrl } from './inaraSearch'
import type { SearchSite } from './searchSite.types'

// Sa recherche d'équipement ne prend pas les vaisseaux.
export const inaraSite: SearchSite = {
  name: 'Inara',
  async open({ items, from, fleetCarriers }) {
    // Inara ignore les systèmes éloignés des zones habitées : le système habité le plus proche sert de départ.
    const start = await fetchNearestInhabitedSystem(from) ?? { name: from.name, distance: 0 }
    const { default: ids } = await import('../data/inaraModules.json')
    const searched = items.filter(item => item.symbol in ids)
    const url = inaraSearchUrl(symbolsOf(searched), ids, start.name, fleetCarriers)
    return url ? { url, around: `${start.name}, à ${Math.round(start.distance)} al de toi`, searched } : null
  },
}

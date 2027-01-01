import { createSellerSearchPage } from '../fetch/outfitting.fetch'
import type { SearchSite } from './searchSite.types'

// L'API enregistre la recherche chez Spansh, qui en rend la page.
export const spanshSite: SearchSite = {
  name: 'Spansh',
  async open({ items, from, fleetCarriers }) {
    const { data } = await createSellerSearchPage(items, from, fleetCarriers)
    return { url: data.url, around: from.name, searched: items }
  },
}

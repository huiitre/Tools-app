import { findByName } from '@/modules/Core/AiTools/aiToolNames'
import { useItemPrices } from '@/modules/Dofus/almanax/composables/useItemPrices'
import { useFetchSearch } from '@/modules/Dofus/catalogue/fetch/catalogue.fetch'
import { CataloguePageSize } from '@/modules/Dofus/catalogue/types/catalogue.types'
import type { Item } from '@/modules/Dofus/item/types/item.types'
import { getItemPriceByMode } from '@/modules/Dofus/item/utils/itemPriceSelector'
import { useDofusConfigStore } from '@/modules/Dofus/preferences/preferences.store'
import { PriceDisplayMode } from '@/modules/Dofus/preferences/types/priceDisplayMode.enum'

// Assez pour les textes les plus courants (« eau », « or » : jusqu'à 2 900 objets).
const SEARCH_PAGES = 30
const LISTED_ZONES = 3
const LISTED_MONSTERS = 4

const PRICE_MODES: Record<PriceDisplayMode, string> = {
  [PriceDisplayMode.USER]: 'mes prix',
  [PriceDisplayMode.COMMUNITY]: 'prix moyens',
  [PriceDisplayMode.LAST]: 'derniers prix relevés',
}

// Prix utilisé par les pages, au choix de l'utilisateur dans les préférences Dofus.
export const priceMode = (): string => PRICE_MODES[useDofusConfigStore().priceDisplayMode]

// 0 : prix inconnu.
export function priceOf(itemId: number): number {
  const price = useItemPrices().get(itemId)
  return price ? getItemPriceByMode(price, useDofusConfigStore().priceDisplayMode) : 0
}

export const knownPrice = (price: number | null | undefined): number | null => price ? Math.round(price) : null

async function searchAll(query: string): Promise<Item[]> {
  const items: Item[] = []
  let page: number | null = 1
  while (page !== null && page <= SEARCH_PAGES) {
    const { data }: { data: { items: Item[]; nextPage: number | null } } = await useFetchSearch({ q: query, page, pageSize: CataloguePageSize.L, sort: 'name', dir: 'ASC' })
    items.push(...data.items)
    page = data.nextPage
  }
  return items
}

// Deux objets peuvent porter le même nom : l'identifiant les départage.
const itemNames = (item: Item): string[] => [`${item.name} (${item.type?.name ?? 'objet'}, niveau ${item.level}, id ${item.id})`, item.name, String(item.id)]

// Le catalogue cherche le texte exact ; à défaut, le mot le plus long, puis tous les mots sont comparés.
export async function findItem(name: string, craftable: boolean): Promise<Item> {
  let found = await searchAll(name.trim())
  if (found.length === 0) found = await searchAll(name.split(/\s+/).sort((a, b) => b.length - a.length)[0])
  return findByName(found.filter(item => !craftable || item.hasRecipe), name, craftable ? 'Objet à recette' : 'Objet', itemNames)
}

// Où l'obtenir : la zone principale d'abord.
export function zonesView(item: Item) {
  return [...item.farmZones ?? []].sort((a, b) => Number(b.isPrimary) - Number(a.isPrimary)).slice(0, LISTED_ZONES).map(zone => ({
    zone: zone.area.name,
    subarea: zone.subarea.name,
    monsters: zone.monsters.slice(0, LISTED_MONSTERS).map(monster => monster.boss ? `${monster.name} (boss)` : monster.name),
  }))
}

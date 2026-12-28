import type { NearestTrader, ShoppingList, ShoppingMaterial } from '../types/engineering.types'
import { traderFamilies, type TraderFamily } from './traderFamilies'

export interface ShoppingOverlayContent {
  // Affiché à la place du reste quand il n'y a rien à échanger ni à trouver.
  message: string | null
  // Familles où il y a un échange à faire, ou un manque que les échanges ne couvrent pas.
  families: TraderFamily[]
  // Ce qui manquera encore une fois les échanges faits, plus hauts grades d'abord.
  toFind: ShoppingMaterial[]
}

// Résumé de la liste de courses pour l'overlay : où échanger, quoi, et ce qu'il restera à trouver.
export function shoppingOverlayContent(list: ShoppingList | null, traders: NearestTrader[]): ShoppingOverlayContent {
  if (!list) return { message: 'Liste de courses pas encore lue', families: [], toFind: [] }
  if (list.materials.length === 0) return { message: 'Wishlist vide', families: [], toFind: [] }
  if (list.stockAt === null) return { message: 'Stock jamais lu : lance le jeu avec Tools ouvert', families: [], toFind: [] }

  const families = traderFamilies(list, traders).filter(entry => entry.trades.length > 0 || entry.uncovered > 0)
  const toFind = list.materials
    .filter(material => material.uncovered > 0)
    .sort((a, b) => (b.grade ?? 0) - (a.grade ?? 0))
  return { message: families.length === 0 && toFind.length === 0 ? 'Tout est réuni' : null, families, toFind }
}

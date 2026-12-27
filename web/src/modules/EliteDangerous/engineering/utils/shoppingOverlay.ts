import type { MaterialTrade, NearestTrader, ShoppingList, ShoppingMaterial } from '../types/engineering.types'
import { TRADER_FAMILIES } from './engineeringLabels'

export interface ShoppingOverlayTrader {
  family: string
  label: string
  // null : pas encore trouvé.
  trader: NearestTrader | null
  trades: MaterialTrade[]
}

export interface ShoppingOverlayContent {
  // Affiché à la place du reste quand il n'y a rien à échanger ni à trouver.
  message: string | null
  traders: ShoppingOverlayTrader[]
  // Ce qui manquera encore une fois les échanges faits, plus hauts grades d'abord.
  toFind: ShoppingMaterial[]
}

// Résumé de la liste de courses pour l'overlay : où échanger, quoi, et ce qu'il restera à trouver.
export function shoppingOverlayContent(list: ShoppingList | null, traders: NearestTrader[]): ShoppingOverlayContent {
  if (!list) return { message: 'Liste de courses pas encore lue', traders: [], toFind: [] }
  if (list.materials.length === 0) return { message: 'Wishlist vide', traders: [], toFind: [] }
  if (list.stockAt === null) return { message: 'Stock jamais lu : lance le jeu avec Tools ouvert', traders: [], toFind: [] }

  const toTrade = TRADER_FAMILIES
    .map(({ family, label }) => ({
      family,
      label,
      trader: traders.find(trader => trader.family === family) ?? null,
      trades: list.trades.filter(trade => trade.family === family),
    }))
    .filter(entry => entry.trades.length > 0)
  const toFind = list.materials
    .filter(material => material.uncovered > 0)
    .sort((a, b) => (b.grade ?? 0) - (a.grade ?? 0))
  return { message: toTrade.length === 0 && toFind.length === 0 ? 'Tout est réuni' : null, traders: toTrade, toFind }
}

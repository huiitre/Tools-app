import { MATERIAL_FAMILIES } from '@/modules/EliteDangerous/shared/utils/materialFamilies'
import type { MaterialTrade, NearestTrader, ShoppingList } from '../types/engineering.types'

export interface TraderFamily {
  family: string
  label: string
  // null : pas encore trouvé.
  trader: NearestTrader | null
  trades: MaterialTrade[]
  // Unités qui manquent, puis ce qu'il en restera une fois les échanges faits.
  missing: number
  uncovered: number
}

// Échanges conseillés par type de courtier, dans l'ordre de l'inventaire du jeu.
export function traderFamilies(list: ShoppingList, traders: NearestTrader[]): TraderFamily[] {
  return MATERIAL_FAMILIES.map(({ family, label }) => {
    const materials = list.materials.filter(material => material.family === family)
    return {
      family,
      label,
      trader: traders.find(trader => trader.family === family) ?? null,
      trades: list.trades.filter(trade => trade.family === family),
      missing: materials.reduce((sum, material) => sum + material.missing, 0),
      uncovered: materials.reduce((sum, material) => sum + material.uncovered, 0),
    }
  })
}

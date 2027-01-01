import { listText } from '@/modules/EliteDangerous/gameTexts/gameText'
import type { MaterialTrade } from '../types/engineering.types'

export function traderLineLabel(category: string): string {
  // Les lignes des bruts n'ont qu'un numéro.
  return /^\d+$/.test(category) ? `Cat. ${category}` : listText('trader_line', category)
}

// Ligne de chaque matériau d'un échange ; celui à donner précise s'il est sur la même.
export function tradeLines({ receive, give }: MaterialTrade): { receive: string; give: string } {
  const same = receive.category === give.category
  return { receive: traderLineLabel(receive.category), give: same ? `${traderLineLabel(give.category)} · même ligne` : traderLineLabel(give.category) }
}

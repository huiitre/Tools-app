import type { StockLine } from '@/modules/EliteDangerous/engineering/types/engineering.types'
import type { NamedCount } from './journal.events'

// Une ligne par objet : le jeu en écrit plusieurs pour le même (volé, lié à une mission).
export function stockLines(items: NamedCount[] | undefined): StockLine[] {
  const counts = new Map<string, number>()
  for (const item of items ?? []) {
    const symbol = item.Name.toLowerCase()
    counts.set(symbol, (counts.get(symbol) ?? 0) + item.Count)
  }
  return [...counts].map(([symbol, count]) => ({ symbol, count }))
}

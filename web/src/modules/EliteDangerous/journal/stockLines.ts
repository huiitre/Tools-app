import type { StockLine } from '@/modules/EliteDangerous/shared/types/stock.types'
import type { NamedCount } from './journal.events'

// Le jeu écrit le même symbole avec ou sans majuscules selon l'événement.
export const symbolOf = (name: string): string => name.toLowerCase()

// « $int_cargorack_size5_class1_name; » et « int_cargorack_size5_class1 » désignent le même objet.
export const bareSymbolOf = (name: string): string => symbolOf(name).replace(/^\$/, '').replace(/(_name)?;$/, '')

// Une ligne par objet : le jeu en écrit plusieurs pour le même (volé, lié à une mission).
export function stockLines(items: NamedCount[] | undefined): StockLine[] {
  const counts = new Map<string, number>()
  for (const item of items ?? []) {
    const symbol = symbolOf(item.Name)
    counts.set(symbol, (counts.get(symbol) ?? 0) + item.Count)
  }
  return [...counts].map(([symbol, count]) => ({ symbol, count }))
}

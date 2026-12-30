import type { ModuleSeller } from '../types/outfitting.types'
import type { NewModule } from './newModules'

// Station avec les modules cherchés qu'elle vend, et ceux qu'il faudra trouver ailleurs.
export interface SellerLine {
  seller: ModuleSeller
  sells: NewModule[]
  lacks: NewModule[]
}

// Un module déjà en réserve ne s'achète pas, un préconçu ne se cherche pas en station.
export const modulesToBuy = (lines: NewModule[]): NewModule[] =>
  lines.filter(({ module, owned, count }) => !module.preEngineered && owned < count)

// Préconçus à se procurer autrement : écartés de la recherche, à signaler.
export const unsearchedModules = (lines: NewModule[]): NewModule[] =>
  lines.filter(({ module, owned, count }) => module.preEngineered && owned < count)

export const symbolsOf = (lines: NewModule[]): string[] => lines.map(line => line.module.item.toLowerCase())

export function sellerLines(stations: ModuleSeller[], wanted: NewModule[]): SellerLine[] {
  const sold = ({ module }: NewModule, seller: ModuleSeller) => seller.modules.includes(module.item.toLowerCase())
  return stations.map(seller => ({
    seller,
    sells: wanted.filter(line => sold(line, seller)),
    lacks: wanted.filter(line => !sold(line, seller)),
  }))
}

export const unsoldModules = (lines: SellerLine[], wanted: NewModule[]): NewModule[] =>
  wanted.filter(module => !lines.some(line => line.sells.includes(module)))

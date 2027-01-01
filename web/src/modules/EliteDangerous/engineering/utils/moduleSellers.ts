import type { ModuleSeller, ShipBuild } from '../types/outfitting.types'
import type { NewModule } from './newModules'

// Module ou vaisseau à acheter, reconnu par son symbole.
export interface WantedItem {
  symbol: string
  label: string
  ship: boolean
}

// Station avec ce qu'elle vend de la liste, et ce qu'il faudra trouver ailleurs. permitRequired : système à permis où le commandant n'est jamais allé.
export interface SellerLine {
  seller: ModuleSeller
  permitRequired: boolean
  sells: WantedItem[]
  lacks: WantedItem[]
}

// Un module déjà en réserve ne s'achète pas, un préconçu ne se cherche pas en station.
export const modulesToBuy = (lines: NewModule[]): NewModule[] =>
  lines.filter(({ module, owned, count }) => !module.preEngineered && owned < count)

// Préconçus à se procurer autrement : écartés de la recherche, à signaler.
export const unsearchedModules = (lines: NewModule[]): NewModule[] =>
  lines.filter(({ module, owned, count }) => module.preEngineered && owned < count)

// Le vaisseau d'un projet s'achète s'il part d'un vaisseau d'usine, pas s'il copie un vaisseau possédé.
export const shipToBuy = (build: ShipBuild): string | null => build.sourceShipId === null ? build.ship : null

export const wantedModule = ({ module }: NewModule, label: string): WantedItem => ({ symbol: module.item.toLowerCase(), label, ship: false })

export const wantedShip = (symbol: string, label: string): WantedItem => ({ symbol: symbol.toLowerCase(), label, ship: true })

export const symbolsOf = (items: WantedItem[]): string[] => items.map(item => item.symbol)

// Les stations où il faut un permis en dernier ; les autres gardent leur ordre.
export function sellerLines(stations: ModuleSeller[], wanted: WantedItem[], hasVisited: (systemId: number) => boolean): SellerLine[] {
  return stations
    .map(seller => ({
      seller,
      permitRequired: seller.needsPermit && !hasVisited(seller.systemId),
      sells: wanted.filter(item => seller.modules.includes(item.symbol)),
      lacks: wanted.filter(item => !seller.modules.includes(item.symbol)),
    }))
    .sort((a, b) => Number(a.permitRequired) - Number(b.permitRequired))
}

export const unsoldItems = (lines: SellerLine[], wanted: WantedItem[]): WantedItem[] =>
  wanted.filter(item => !lines.some(line => line.sells.includes(item)))

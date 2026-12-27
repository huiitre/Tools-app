import type { GameItem, StockLine } from '@/modules/EliteDangerous/shared/types/stock.types'
import { displayName } from '@/modules/EliteDangerous/shared/utils/displayName'
import { MATERIAL_FAMILIES } from '@/modules/EliteDangerous/shared/utils/materialFamilies'

// Les drones sont une marchandise pour le jeu.
const LIMPETS = 'drones'

export interface OnBoardLine {
  symbol: string
  name: string
  grade: number | null
  count: number
}

export interface OnBoardGroup {
  label: string
  icon: string
  total: number
  lines: OnBoardLine[]
}

function toLine(stock: StockLine, items: Map<string, GameItem>): OnBoardLine {
  const item = items.get(stock.symbol)
  return { symbol: stock.symbol, name: item ? displayName(item) : stock.symbol, grade: item?.grade ?? null, count: stock.count }
}

function toGroup(label: string, icon: string, lines: OnBoardLine[]): OnBoardGroup {
  return {
    label,
    icon,
    total: lines.reduce((sum, line) => sum + line.count, 0),
    lines: lines.sort((a, b) => (b.grade ?? 0) - (a.grade ?? 0) || a.name.localeCompare(b.name, 'fr')),
  }
}

// Matériaux possédés par type, plus hauts grades d'abord. Un matériau que Tools ne connaît pas garde son symbole, à part.
export function materialGroups(stock: StockLine[], items: Map<string, GameItem>): OnBoardGroup[] {
  const owned = stock.filter(line => line.count > 0)
  const known = MATERIAL_FAMILIES.map(({ family, label, icon }) =>
    toGroup(label, icon, owned.filter(line => items.get(line.symbol)?.family === family).map(line => toLine(line, items))))
  const unknown = owned.filter(line => !items.has(line.symbol))
  return unknown.length > 0 ? [...known, toGroup('Non reconnus', 'mdi-help', unknown.map(line => toLine(line, items)))] : known
}

// Contenu de la soute ; les drones en tête, même à zéro.
export function cargoGroup(cargo: StockLine[], items: Map<string, GameItem>): OnBoardGroup {
  const goods = toGroup('Soute', 'mdi-package-variant-closed', cargo.filter(line => line.symbol !== LIMPETS && line.count > 0).map(line => toLine(line, items)))
  const limpets = cargo.find(line => line.symbol === LIMPETS)?.count ?? 0
  return { ...goods, total: goods.total + limpets, lines: [{ symbol: LIMPETS, name: 'Drones', grade: null, count: limpets }, ...goods.lines] }
}

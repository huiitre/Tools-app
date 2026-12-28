import { describe, expect, it } from 'vitest'
import type { MaterialTrade, NearestTrader, ShoppingList, ShoppingMaterial } from '../types/engineering.types'
import { shoppingOverlayContent } from './shoppingOverlay'

const material = (symbol: string, grade: number | null, missing: number, uncovered: number): ShoppingMaterial =>
  ({ symbol, name: symbol, nameFr: null, family: 'RAW_MATERIAL', grade, needed: 9, owned: 9 - missing, missing, uncovered })
const list = (materials: ShoppingMaterial[], families: string[] = [], stockAt: string | null = 't'): ShoppingList =>
  ({ commanderFid: 'F1', stockAt, materials, lines: [], crafts: [], trades: families.map(family => ({ family }) as MaterialTrade) })
const trader = { family: 'ENCODED_MATERIAL', station: 'Songzi' } as NearestTrader

describe("contenu de l'overlay de la liste de courses", () => {
  it('ne garde que les courtiers utiles et ce que les échanges ne couvrent pas, plus hauts grades d’abord', () => {
    const content = shoppingOverlayContent(
      list([material('couvert', 5, 3, 0), material('sans grade', null, 1, 1), material('g2', 2, 4, 2), material('g4', 4, 1, 1)], ['ENCODED_MATERIAL', 'RAW_MATERIAL']),
      [trader, { ...trader, family: 'MANUFACTURED_MATERIAL' }])

    expect(content.message).toBeNull()
    expect(content.families.map(entry => [entry.label, entry.trader?.station ?? null])).toEqual([['Bruts', null], ['Encodés', 'Songzi']])
    expect(content.toFind.map(entry => entry.symbol)).toEqual(['g4', 'g2', 'sans grade'])
  })

  it('additionne le manque par famille, même sans aucun échange à y faire', () => {
    const manufactured = { ...material('fabriqué', 3, 6, 6), family: 'MANUFACTURED_MATERIAL' }
    const content = shoppingOverlayContent(
      list([material('a', 4, 5, 2), material('b', 2, 4, 1), manufactured, { ...material('encodé', 1, 3, 0), family: 'ENCODED_MATERIAL' }], ['RAW_MATERIAL', 'ENCODED_MATERIAL']), [])

    expect(content.families.map(entry => [entry.label, entry.uncovered, entry.trades.length])).toEqual([['Bruts', 3, 1], ['Fabriqués', 6, 0], ['Encodés', 0, 1]])
  })

  it('dit pourquoi il n’y a rien à montrer', () => {
    expect(shoppingOverlayContent(null, []).message).toContain('pas encore lue')
    expect(shoppingOverlayContent(list([]), []).message).toBe('Wishlist vide')
    expect(shoppingOverlayContent(list([material('a', 1, 9, 9)], [], null), []).message).toContain('Stock jamais lu')
    expect(shoppingOverlayContent(list([material('a', 1, 0, 0)]), []).message).toBe('Tout est réuni')
  })
})

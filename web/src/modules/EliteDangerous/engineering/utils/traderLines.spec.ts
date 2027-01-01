import { describe, expect, it } from 'vitest'
import type { MaterialTrade, TradeSide } from '../types/engineering.types'
import { tradeLines } from './traderLines'

const side = (category: string): TradeSide => ({ symbol: category, name: category, nameFr: null, category, grade: 3, count: 1 })
const trade = (receive: string, give: string): MaterialTrade => ({ family: 'RAW_MATERIAL', receive: side(receive), give: side(give) })

describe('lignes chez le courtier', () => {
  it('signale deux matériaux de la même ligne', () => {
    expect(tradeLines(trade('Shielding', 'Shielding'))).toEqual({ receive: 'Protection', give: 'Protection · même ligne' })
    expect(tradeLines(trade('3', '3'))).toEqual({ receive: 'Cat. 3', give: 'Cat. 3 · même ligne' })
  })

  it('nomme chaque ligne quand elles diffèrent', () => {
    expect(tradeLines(trade('Chemical', 'Shielding'))).toEqual({ receive: 'Chimie', give: 'Protection' })
  })
})

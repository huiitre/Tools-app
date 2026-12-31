import { describe, expect, it } from 'vitest'
import type { FleetModule } from '@/modules/EliteDangerous/ship/types/ship.types'
import type { Blueprint, BlueprintIngredient, WishlistLine } from '../types/engineering.types'
import { defaultRolls, draftIngredients, moduleOfLine } from './wishlistDraft'

const ingredient = (symbol: string, grade: number, count = 1): BlueprintIngredient =>
  ({ symbol, name: symbol, nameFr: null, family: 'RAW_MATERIAL', grade, count })

const range: Blueprint = {
  target: 'Frame Shift Drive', name: 'Increased FSD Range', experimental: false, journalCodes: ['fsd_longrange'],
  grades: [1, 2, 3, 4, 5].map(grade => ({ grade, ingredients: [ingredient(`m${grade}`, grade), ingredient('carbon', 1)], engineers: [], effects: [] })),
}
const massManager: Blueprint = {
  target: 'Frame Shift Drive', name: 'Mass Manager', experimental: true, journalCodes: [],
  grades: [{ grade: null, ingredients: [ingredient('carbon', 1, 5)], engineers: [], effects: [] }],
}
const fsd = (level: number, quality: number, blueprint = 'Increased FSD Range'): FleetModule => ({
  slot: 'FrameShiftDrive', item: 'int_hyperdrive_size5_class5', name: 'Frame Shift Drive', nameFr: null, category: 'standard', class: 5, rating: 'A',
  mount: null, target: 'Frame Shift Drive', blueprint, experimental: null,
  engineering: { blueprintId: 1, blueprintName: 'FSD_LongRange', level, quality, engineer: null, engineerId: null, experimentalEffect: null, modifiers: [] },
})

describe('brouillon de ligne de wishlist', () => {
  it('propose autant d’essais que le grade, pour les grades restants', () => {
    expect(defaultRolls(range, null)).toEqual([1, 2, 3, 4, 5])
    expect(defaultRolls(range, fsd(3, 0.4))).toEqual([0, 0, 3, 4, 5])
    expect(defaultRolls(range, fsd(5, 1))).toEqual([0, 0, 0, 0, 0])
    expect(defaultRolls(range, fsd(5, 1, 'Faster FSD Boot Sequence'))).toEqual([1, 2, 3, 4, 5])
  })

  it('s’arrête au grade maximum choisi', () => {
    expect(defaultRolls(range, null, 3)).toEqual([1, 2, 3, 0, 0])
    expect(defaultRolls(range, fsd(2, 1), 4)).toEqual([0, 0, 3, 4, 0])
  })

  it('totalise les matériaux des essais et de l’expérimental', () => {
    expect(draftIngredients(range, [0, 0, 0, 2, 3], massManager).map(item => `${item.symbol} ${item.count}`))
      .toEqual(['carbon 10', 'm4 2', 'm5 3'])
  })

  it('retrouve le module d’une ligne, ou un module nu s’il a changé', () => {
    const line: WishlistLine = {
      id: 1, buildId: null, createdAt: '', commanderFid: 'F1', shipId: 13, slot: 'FrameShiftDrive', module: 'int_hyperdrive_size5_class5',
      target: 'Frame Shift Drive', blueprint: 'Increased FSD Range', rolls: [0, 0, 0, 0, 1], manualRolls: true, experimental: null,
    }
    const ship = { shipId: 13, type: 'mandalay', name: null, ident: null, at: '', modules: [fsd(3, 1)] }

    expect(moduleOfLine(line, [ship])).toBe(ship.modules[0])
    expect(moduleOfLine(line, [])).toMatchObject({ slot: 'FrameShiftDrive', target: 'Frame Shift Drive', engineering: null })
  })
})

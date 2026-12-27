import { describe, expect, it } from 'vitest'
import type { StoredItem } from '@/modules/EliteDangerous/engineering/types/engineering.types'
import { cargoGroup, materialGroups } from './onBoard'

const item = (symbol: string, family: string, grade: number | null, nameFr: string | null = null): [string, StoredItem] =>
  [symbol, { symbol, name: `${symbol} (en)`, nameFr, family, grade }]
const items = new Map([
  item('iron', 'RAW_MATERIAL', 1, 'Fer'), item('zinc', 'RAW_MATERIAL', 2, 'Zinc'), item('arsenic', 'RAW_MATERIAL', 2),
  item('gold', 'COMMODITY', null, 'Or'), item('drones', 'COMMODITY', null, 'Drone'),
])

describe('ce qui est à bord', () => {
  it('range les matériaux possédés par type, plus hauts grades d’abord, avec leur total', () => {
    const groups = materialGroups([{ symbol: 'iron', count: 5 }, { symbol: 'zinc', count: 3 }, { symbol: 'arsenic', count: 1 }, { symbol: 'gold', count: 0 }], items)
    expect(groups.map(group => [group.label, group.total])).toEqual([['Bruts', 9], ['Fabriqués', 0], ['Encodés', 0]])
    expect(groups[0].lines.map(line => line.name)).toEqual(['arsenic (en)', 'Zinc', 'Fer'])
  })

  it('ne perd pas un matériau inconnu de Tools', () => {
    expect(materialGroups([{ symbol: 'nouveau', count: 2 }], items).at(-1)).toMatchObject({ label: 'Non reconnus', total: 2 })
  })

  it('compte les drones dans la soute et les montre toujours', () => {
    expect(cargoGroup([{ symbol: 'gold', count: 4 }, { symbol: 'drones', count: 10 }], items)).toMatchObject({
      total: 14, lines: [{ name: 'Drones', count: 10 }, { name: 'Or', count: 4 }],
    })
    expect(cargoGroup([], items)).toMatchObject({ total: 0, lines: [{ name: 'Drones', count: 0 }] })
  })
})

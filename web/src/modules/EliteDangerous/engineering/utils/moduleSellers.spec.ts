import { describe, expect, it } from 'vitest'
import type { FittedModule, ModuleSeller } from '../types/outfitting.types'
import { modulesToBuy, sellerLines, symbolsOf, unsearchedModules, unsoldModules } from './moduleSellers'
import type { NewModule } from './newModules'

const line = (item: string, count = 1, owned = 0, preEngineered = false): NewModule =>
  ({ module: { key: item, item, preEngineered } as FittedModule, count, owned, systems: [] })
const station = (name: string, ...modules: string[]): ModuleSeller =>
  ({ station: name, system: 'Sol', distance: 1, distanceToArrival: 1, pad: 'L', readAt: null, modules })

describe('stations qui vendent les modules d\'un projet', () => {
  it('ne cherche ni ce qui est en réserve ni un préconçu', () => {
    const lines = [line('Scoop'), line('hull', 1, 1), line('cannon', 3, 2), line('drive', 1, 0, true)]
    expect(symbolsOf(modulesToBuy(lines))).toEqual(['scoop', 'cannon'])
    expect(symbolsOf(unsearchedModules(lines))).toEqual(['drive'])
  })

  it('dit ce que chaque station vend, ce qui lui manque, et ce qui est introuvable', () => {
    const [scoop, hull, cannon] = [line('Scoop'), line('hull'), line('cannon')]
    const lines = sellerLines([station('A', 'scoop', 'hull'), station('B', 'hull')], [scoop, hull, cannon])

    expect(lines[0]).toMatchObject({ sells: [scoop, hull], lacks: [cannon] })
    expect(lines[1]).toMatchObject({ sells: [hull], lacks: [scoop, cannon] })
    expect(unsoldModules(lines, [scoop, hull, cannon])).toEqual([cannon])
  })
})

import { describe, expect, it } from 'vitest'
import type { StoredModule } from '@/modules/EliteDangerous/ship/types/ship.types'
import type { BuildSheet, FittedModule } from '../types/outfitting.types'
import { newModules } from './newModules'

const module = (item: string, grade: number | null = null, preEngineered = false) => ({
  key: preEngineered ? `${item}_pre` : item, item, preEngineered, engineering: grade && { blueprint: 'Overcharged', grade, experimental: null, modifiers: null },
}) as unknown as FittedModule
const sheet = (...modules: (FittedModule | null)[]) => ({
  slots: modules.map((fitted, index) => ({ slot: `Slot0${index}`, category: 'internal', size: 5, module: fitted })),
}) as unknown as BuildSheet
const stored = (item: string, system: string | null = 'Wolf 359'): StoredModule => ({ item, storageSlot: 1, marketId: 1, system })

const HULL = 'int_hullreinforcement_size4_class2'
const SCOOP = 'int_fuelscoop_size4_class5'
const CANNON = 'hpt_slugshot_gimbal_medium'

describe('nouveaux modules d\'un projet', () => {
  it('ne montre que ce que le vaisseau de départ n\'a pas', () => {
    expect(newModules(sheet(module(SCOOP), module(HULL)), sheet(module(HULL), null), [])).toMatchObject([{ module: { item: SCOOP }, count: 1, owned: 0 }])
  })

  it('ignore un module déplacé, amélioré autrement ou retiré', () => {
    expect(newModules(sheet(module(HULL, 5), module(SCOOP), null), sheet(module(SCOOP), module(HULL), module(CANNON)), [])).toEqual([])
  })

  it('compte les exemplaires en plus, et ceux déjà en réserve', () => {
    const start = sheet(module(CANNON), null, null, null)
    const project = sheet(...Array.from({ length: 4 }, () => module(CANNON)))
    expect(newModules(project, start, [stored(CANNON), stored(CANNON, null), stored(HULL)]))
      .toMatchObject([{ count: 3, owned: 2, systems: ['Wolf 359', 'en transfert'] }])
    // Pas plus que ce que le projet demande.
    expect(newModules(sheet(module(CANNON)), sheet(null), [stored(CANNON), stored(CANNON)])).toMatchObject([{ count: 1, owned: 1, systems: ['Wolf 359'] }])
  })

  it('ne dit pas possédé un module préconçu', () => {
    expect(newModules(sheet(module(CANNON, null, true)), sheet(null), [stored(CANNON)])).toMatchObject([{ count: 1, owned: 0 }])
  })
})

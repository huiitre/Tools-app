import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import type { JournalEvent } from '@/modules/EliteDangerous/journal/journal.types'
import type { CommanderObservation } from '../types/commander.types'

// Événements du journal réel du 21/12/2026, réduits aux champs utiles.
const at = (minute: number) => `2026-12-21T19:${String(minute).padStart(2, '0')}:00Z`
const event = (name: string, minute: number, extra: object): JournalEvent => ({ timestamp: at(minute), event: name, ...extra })
const loadGame: JournalEvent = { timestamp: at(0), event: 'LoadGame', FID: 'F1', Commander: 'Test', Credits: 1 }

let dispatcher: typeof import('@/modules/EliteDangerous/journal/journal.dispatcher')
let inventory: ReturnType<typeof import('../store/inventory.store').useInventoryStore>
let engineers: ReturnType<typeof import('../store/engineers.store').useEngineersStore>
const observe = vi.fn()

const play = (events: JournalEvent[]) => dispatcher.dispatchJournalBatch({ sessionStart: false, live: true, events })
const seen = (): Partial<CommanderObservation>[] => observe.mock.calls.map(call => call[0])
const lastMaterials = () => seen().filter(item => item.materials).at(-1)!.materials!

beforeEach(async () => {
  vi.resetModules()
  observe.mockClear()
  setActivePinia(createPinia())
  dispatcher = await import('@/modules/EliteDangerous/journal/journal.dispatcher')
  const { useCommanderSyncStore } = await import('../store/commanderSync.store')
  vi.spyOn(useCommanderSyncStore(), 'observe').mockImplementation(observe)
  inventory = (await import('../store/inventory.store')).useInventoryStore()
  engineers = (await import('../store/engineers.store')).useEngineersStore()
  const { connectCommanderToJournal } = await import('./commander.journal')
  connectCommanderToJournal()
  const { connectInventoryToJournal } = await import('./inventory.journal')
  connectInventoryToJournal()
  const { connectEngineersToJournal } = await import('./engineers.journal')
  connectEngineersToJournal()
  play([loadGame])
})

describe('inventaire et ingénieurs du commandant depuis le journal', () => {
  it('suit le stock de matériaux : relevé complet, ramassage, échange, craft', () => {
    play([
      event('Materials', 1, {
        Raw: [{ Name: 'carbon', Count: 60 }, { Name: 'ruthenium', Count: 2 }],
        Manufactured: [{ Name: 'imperialshielding', Count: 40 }],
        Encoded: [{ Name: 'disruptedwakeechoes', Count: 3 }],
      }),
      event('MaterialCollected', 2, { Category: 'Raw', Name: 'ruthenium', Count: 3 }),
      event('MaterialTrade', 3, {
        Paid: { Material: 'imperialshielding', Category: 'Manufactured', Quantity: 30 },
        Received: { Material: 'pharmaceuticalisolators', Category: 'Manufactured', Quantity: 5 },
      }),
      event('EngineerCraft', 4, { Ingredients: [{ Name: 'disruptedwakeechoes', Count: 1 }, { Name: 'soontillrelics', Count: 3 }] }),
    ])

    expect(inventory.materials).toEqual(lastMaterials())
    expect(lastMaterials()).toEqual({
      items: [
        { symbol: 'carbon', count: 60 },
        { symbol: 'ruthenium', count: 5 },
        { symbol: 'imperialshielding', count: 10 },
        { symbol: 'disruptedwakeechoes', count: 2 },
        { symbol: 'pharmaceuticalisolators', count: 5 },
      ],
      at: at(4),
    })
  })

  it('ne dépasse pas le maximum du jeu, puis retire les échanges du stock réel', async () => {
    const { useGameItemsStore } = await import('@/modules/EliteDangerous/shared/store/gameItems.store')
    const proto = { symbol: 'protoheatradiators', name: 'Proto Heat Radiators', nameFr: 'Proto-radiateurs', family: 'MANUFACTURED_MATERIAL', grade: 5 }
    useGameItemsStore().items = new Map([[proto.symbol, proto]])
    const count = () => inventory.materials!.items.find(line => line.symbol === proto.symbol)!.count
    play([event('Materials', 1, { Raw: [], Manufactured: [], Encoded: [] })])
    // Émission du 01/01/2027 : 34 fois 3 ramassés, 100 en soute.
    for (let i = 0; i < 34; i++) play([event('MaterialCollected', 2, { Category: 'Manufactured', Name: proto.symbol, Count: 3 })])
    expect(count()).toBe(100)

    play([event('MaterialTrade', 3, {
      Paid: { Material: proto.symbol, Category: 'Manufactured', Quantity: 99 },
      Received: { Material: 'heatvanes', Category: 'Manufactured', Quantity: 49 },
    })])
    expect(count()).toBe(1)
  })

  it('prend le casier dans ShipLocker.json quand le journal ne donne pas son contenu, et garde le relevé le plus récent', () => {
    const locker = (count: number) => ({ Items: [], Components: [], Consumables: [], Data: [{ Name: 'manuals', Count: count }] })
    play([event('ShipLocker', 2, {})])
    expect(observe).not.toHaveBeenCalled()

    dispatcher.dispatchGameStateFile({ name: 'ShipLocker.json', content: event('ShipLocker', 2, locker(1)) })
    play([event('ShipLocker', 1, locker(9))])
    expect(seen().at(-1)).toEqual({ shipLocker: { items: [], components: [], consumables: [], data: [{ symbol: 'manuals', count: 1 }], at: at(2) } })
  })

  it('garde le rang d’un ingénieur quand seule sa progression change', () => {
    play([
      event('EngineerProgress', 1, { Engineers: [
        { Engineer: 'Felicity Farseer', EngineerID: 300100, Progress: 'Unlocked', Rank: 5, RankProgress: 0 },
        { Engineer: 'The Sarge', EngineerID: 300040, Progress: 'Known' },
      ] }),
      event('EngineerProgress', 2, { Engineer: 'The Sarge', EngineerID: 300040, Progress: 'Invited' }),
    ])

    expect(seen().at(-1)!.engineers).toEqual({
      engineers: [
        { engineerId: 300100, name: 'Felicity Farseer', progress: 'Unlocked', rank: 5, rankProgress: 0 },
        { engineerId: 300040, name: 'The Sarge', progress: 'Invited', rank: null, rankProgress: null },
      ],
      at: at(2),
    })
  })

  it('ne mélange pas les matériaux de deux commandants', () => {
    play([
      event('Materials', 1, { Raw: [{ Name: 'carbon', Count: 60 }], Manufactured: [], Encoded: [] }),
      { ...loadGame, FID: 'F2', timestamp: at(2) },
      event('MaterialCollected', 3, { Category: 'Raw', Name: 'iron', Count: 3 }),
    ])
    expect(inventory.materials).toBeNull()
    expect(observe).toHaveBeenCalledTimes(1)
  })

  it('garde l’état des ingénieurs déjà enregistré s’il est plus récent que le journal relu', () => {
    const rank5 = { engineerId: 300100, name: 'Felicity Farseer', progress: 'Unlocked', rank: 5, rankProgress: 0 }
    engineers.setEngineers({ commanderFid: 'F1', engineers: [rank5], at: at(30) })
    play([event('EngineerProgress', 1, { Engineer: 'Felicity Farseer', EngineerID: 300100, Progress: 'Unlocked', Rank: 2 })])
    expect(engineers.engineers).toEqual([rank5])

    play([event('EngineerProgress', 40, { Engineer: 'Felicity Farseer', EngineerID: 300100, Progress: 'Unlocked', Rank: 4 })])
    expect(engineers.engineers[0].rank).toBe(4)
  })
})

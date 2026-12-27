import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import type { JournalEvent } from '@/modules/EliteDangerous/journal/journal.types'
import type { EngineeringObservation } from '../types/engineering.types'

// Événements du journal réel du 21/12/2026, réduits aux champs utiles.
const at = (minute: number) => `2026-12-21T19:${String(minute).padStart(2, '0')}:00Z`
const event = (name: string, minute: number, extra: object): JournalEvent => ({ timestamp: at(minute), event: name, ...extra })
const loadGame: JournalEvent = { timestamp: at(0), event: 'LoadGame', FID: 'F1', Commander: 'Test', Credits: 1 }

let dispatcher: typeof import('@/modules/EliteDangerous/journal/journal.dispatcher')
const observe = vi.fn()

const play = (events: JournalEvent[]) => dispatcher.dispatchJournalBatch({ sessionStart: false, live: true, events })
const seen = (): Partial<EngineeringObservation>[] => observe.mock.calls.map(call => call[2])
const lastMaterials = () => seen().filter(item => item.materials).at(-1)!.materials!

beforeEach(async () => {
  vi.resetModules()
  observe.mockClear()
  setActivePinia(createPinia())
  dispatcher = await import('@/modules/EliteDangerous/journal/journal.dispatcher')
  const { useEngineeringStore } = await import('../store/engineering.store')
  vi.spyOn(useEngineeringStore(), 'observe').mockImplementation(observe)
  const { connectCommanderToJournal } = await import('@/modules/EliteDangerous/commander/journal/commander.journal')
  connectCommanderToJournal()
  const { connectEngineeringToJournal } = await import('./engineering.journal')
  connectEngineeringToJournal()
  play([loadGame])
})

describe('ingénierie depuis le journal', () => {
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

    expect(observe.mock.lastCall!.slice(0, 2)).toEqual(['F1', 'Test'])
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

  it('prend la soute et le casier dans les fichiers du jeu quand le journal ne donne pas leur contenu', () => {
    play([event('Cargo', 1, { Vessel: 'Ship', Count: 2 }), event('ShipLocker', 1, {})])
    expect(observe).not.toHaveBeenCalled()

    dispatcher.dispatchGameStateFile({ name: 'Cargo.json', content: event('Cargo', 1, { Vessel: 'Ship', Count: 2, Inventory: [{ Name: 'Gold', Count: 2 }] }) })
    dispatcher.dispatchGameStateFile({ name: 'ShipLocker.json', content: event('ShipLocker', 1, { Items: [], Components: [], Consumables: [], Data: [{ Name: 'manuals', Count: 1 }] }) })
    expect(seen()).toEqual([
      { cargo: { items: [{ symbol: 'gold', count: 2 }], at: at(1) } },
      { shipLocker: { items: [], components: [], consumables: [], data: [{ symbol: 'manuals', count: 1 }], at: at(1) } },
    ])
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

  it('lit l’équipement d’un vaisseau, les vaisseaux au hangar et les ventes', () => {
    play([
      event('Loadout', 1, {
        Ship: 'explorer_nx', ShipID: 13, ShipName: '', ShipIdent: 'HU-20E', Rebuy: 1, MaxJumpRange: 93, FuelCapacity: { Main: 128, Reserve: 1 },
        Modules: [
          { Slot: 'MainEngines', Item: 'int_engine_size7_class2', Engineering: {
            Engineer: 'Professor Palin', EngineerID: 300220, BlueprintID: 128673659, BlueprintName: 'Engine_Dirty', Level: 5, Quality: 1,
            Modifiers: [{ Label: 'PowerDraw', Value: 7.66, OriginalValue: 6.84, LessIsGood: 1 }, { Label: 'WeaponMode', ValueStr: 'x' }],
          } },
          { Slot: 'Armour', Item: 'Explorer_NX_Armour_Grade1' },
        ],
      }),
      event('StoredShips', 2, { MarketID: 1, ShipsHere: [], ShipsRemote: [{ ShipID: 6, ShipType: 'CobraMkIII', Name: '' }] }),
      event('ShipyardSell', 3, { ShipType: 'cobramkiii', SellShipID: 6 }),
    ])

    const [loadout, stored, sold] = seen()
    expect(loadout.ships).toEqual([{
      shipId: 13, type: 'explorer_nx', name: null, ident: 'HU-20E', at: at(1),
      modules: [
        { slot: 'MainEngines', item: 'int_engine_size7_class2', engineering: {
          blueprintId: 128673659, blueprintName: 'Engine_Dirty', level: 5, quality: 1, engineer: 'Professor Palin', engineerId: 300220,
          experimentalEffect: null, modifiers: [{ label: 'PowerDraw', value: 7.66, originalValue: 6.84, lessIsGood: true }],
        } },
        { slot: 'Armour', item: 'explorer_nx_armour_grade1', engineering: null },
      ],
    }])
    expect(stored.ships).toEqual([{ shipId: 6, type: 'cobramkiii', name: null, ident: null, modules: null, at: at(2) }])
    expect(sold.soldShips).toEqual([{ shipId: 6, at: at(3) }])
  })
})

import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import type { JournalEvent } from '@/modules/EliteDangerous/journal/journal.types'

let dispatcher: typeof import('@/modules/EliteDangerous/journal/journal.dispatcher')
let ship: ReturnType<typeof import('@/modules/EliteDangerous/ship/store/ship.store').useShipStore>

const at = (minute: number) => `2026-12-21T19:${String(minute).padStart(2, '0')}:00Z`
const event = (name: string, minute: number, extra: object): JournalEvent => ({ timestamp: at(minute), event: name, ...extra })
const observe = vi.fn()
const play = (events: JournalEvent[]) => dispatcher.dispatchJournalBatch({ sessionStart: false, live: true, events })

beforeEach(async () => {
  vi.resetModules()
  const { setGameTexts } = await import('@/modules/EliteDangerous/gameTexts/gameText')
  setGameTexts({ 'ship.mandalay': 'Mandalay' })
  observe.mockClear()
  setActivePinia(createPinia())
  const { useCommanderSyncStore } = await import('@/modules/EliteDangerous/commander/store/commanderSync.store')
  vi.spyOn(useCommanderSyncStore(), 'observe').mockImplementation(observe)
  dispatcher = await import('@/modules/EliteDangerous/journal/journal.dispatcher')
  const { connectShipToJournal } = await import('./ship.journal')
  connectShipToJournal()
  ship = (await import('@/modules/EliteDangerous/ship/store/ship.store')).useShipStore()
})

describe('carburant', () => {
  it('lit le niveau dans Status.json et la capacité dans Loadout', () => {
    dispatcher.dispatchJournalBatch({ sessionStart: false, live: false, events: [{ timestamp: 't', event: 'Loadout', FuelCapacity: { Main: 32, Reserve: 0.5 } }] })
    dispatcher.dispatchGameStateFile({ name: 'Status.json', content: { timestamp: 't', event: 'Status', Fuel: { FuelMain: 30.5, FuelReservoir: 0.41 } } })
    expect(ship.fuel).toEqual({ main: 30.5, reservoir: 0.41, capacity: 32 })
  })

  it('garde le dernier niveau quand le commandant quitte le vaisseau', () => {
    dispatcher.dispatchGameStateFile({ name: 'Status.json', content: { timestamp: 't', event: 'Status', Fuel: { FuelMain: 20, FuelReservoir: 0.4 } } })
    dispatcher.dispatchGameStateFile({ name: 'Status.json', content: { timestamp: 't', event: 'Status', Flags: 0 } })
    expect(ship.fuel?.main).toBe(20)
  })
})

describe('vaisseau piloté', () => {
  it('lit le modèle, le nom, l\'immatriculation, le rachat et la portée dans Loadout', () => {
    dispatcher.dispatchJournalBatch({ sessionStart: false, live: false, events: [{
      timestamp: 't', event: 'Loadout', ShipID: 8, Ship: 'mandalay', ShipName: '', ShipIdent: 'HU-06M', Rebuy: 3198551, MaxJumpRange: 96.853317, FuelCapacity: { Main: 32, Reserve: 0.5 },
    }] })
    expect(ship.info).toEqual({ id: 8, type: 'Mandalay', name: null, ident: 'HU-06M', rebuy: 3198551, maxJumpRangeLy: 96.853317 })
  })

  it('lit la soute du vaisseau, pas celle du SRV, et la suit dans Cargo.json quand le journal ne donne que le total', () => {
    const inventory = (gold: number) => [{ Name: 'Gold', Count: gold, Stolen: 0 }, { Name: 'gold', Count: 1, Stolen: 1 }, { Name: 'drones', Count: 4, Stolen: 0 }]
    dispatcher.dispatchJournalBatch({ sessionStart: false, live: true, events: [
      { timestamp: '1', event: 'Loadout', Ship: 'mandalay', CargoCapacity: 96, FuelCapacity: { Main: 32, Reserve: 0.5 } },
      { timestamp: '1', event: 'Cargo', Vessel: 'Ship', Count: 12, Inventory: inventory(7) },
      { timestamp: '2', event: 'Cargo', Vessel: 'SRV', Count: 2, Inventory: inventory(0) },
      { timestamp: '3', event: 'Cargo', Vessel: 'Ship', Count: 5 },
    ] })
    expect(ship.cargoTonnes).toBe(12)
    expect(ship.cargoCapacity).toBe(96)

    dispatcher.dispatchGameStateFile({ name: 'Cargo.json', content: { timestamp: '3', event: 'Cargo', Vessel: 'Ship', Count: 5, Inventory: inventory(0) } as JournalEvent })
    expect(ship.cargo?.items).toEqual([{ symbol: 'gold', count: 1 }, { symbol: 'drones', count: 4 }])
    expect(ship.cargoTonnes).toBe(5)

    // Journal lu après le fichier : le relevé plus ancien ne revient pas.
    dispatcher.dispatchJournalBatch({ sessionStart: false, live: true, events: [{ timestamp: '2', event: 'Cargo', Vessel: 'Ship', Count: 12, Inventory: inventory(7) } as JournalEvent] })
    expect(ship.cargoTonnes).toBe(5)
    // L'API reçoit la même soute que l'écran.
    expect(observe.mock.lastCall![0].cargo).toEqual(ship.cargo)
  })
})

describe('flotte envoyée à l’API', () => {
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

    const [loadout, stored, sold] = observe.mock.calls.map(call => call[0])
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

describe('modules en réserve', () => {
  const CARRIER = 3713152768
  const stored = (minute: number) => event('StoredModules', minute, {
    MarketID: CARRIER, StationName: 'W6W-0VZ', StarSystem: 'Wolf 359',
    Items: [
      { Name: '$hpt_slugshot_gimbal_medium_name;', StorageSlot: 580, StarSystem: 'Wolf 359', MarketID: CARRIER },
      { Name: '$int_cargorack_size5_class1_name;', StorageSlot: 579, StarSystem: 'Duamta', MarketID: 12 },
    ],
  })
  const items = async () => {
    const { useModuleStorageStore } = await import('@/modules/EliteDangerous/ship/store/moduleStorage.store')
    return useModuleStorageStore().storage?.modules.map(module => [module.item, module.system]) ?? null
  }

  beforeEach(async () => {
    const { useCommanderStore } = await import('@/modules/EliteDangerous/commander/store/commander.store')
    useCommanderStore().setCommander('F1', 'Test', at(0))
  })

  it('reste inconnue sans relevé complet', async () => {
    play([event('ModuleStore', 1, { MarketID: CARRIER, StoredItem: '$int_fuelscoop_size1_class5_name;' })])
    expect(await items()).toBeNull()
  })

  it('suit achats, rangements, reprises, ventes et transferts entre deux relevés', async () => {
    play([stored(1)])
    expect(await items()).toEqual([['hpt_slugshot_gimbal_medium', 'Wolf 359'], ['int_cargorack_size5_class1', 'Duamta']])

    play([
      event('ModuleBuy', 2, { MarketID: CARRIER, BuyItem: '$int_fuelscoop_size4_class5_name;', StoredItem: '$int_hullreinforcement_size4_class2_name;' }),
      event('ModuleRetrieve', 3, { MarketID: CARRIER, RetrievedItem: '$hpt_slugshot_gimbal_medium_name;', SwapOutItem: '$hpt_multicannon_gimbal_medium_name;' }),
      event('FetchRemoteModule', 4, { StorageSlot: 579, StoredItem: '$int_cargorack_size5_class1_name;' }),
    ])
    expect(await items()).toEqual([
      ['int_cargorack_size5_class1', null], ['int_hullreinforcement_size4_class2', 'Wolf 359'], ['hpt_multicannon_gimbal_medium', 'Wolf 359'],
    ])

    play([event('ModuleSellRemote', 5, { StorageSlot: 579, SellItem: '$int_cargorack_size5_class1_name;' })])
    expect(await items()).toEqual([['int_hullreinforcement_size4_class2', 'Wolf 359'], ['hpt_multicannon_gimbal_medium', 'Wolf 359']])

    // Transféré puis repris à l'arrivée, sans nouveau relevé.
    play([stored(6), event('FetchRemoteModule', 7, { StorageSlot: 579, StoredItem: '$int_cargorack_size5_class1_name;' })])
    play([event('ModuleRetrieve', 8, { MarketID: CARRIER, RetrievedItem: '$int_cargorack_size5_class1_name;' })])
    expect(await items()).toEqual([['hpt_slugshot_gimbal_medium', 'Wolf 359']])
  })

  it('retrouve un module rangé puis vendu avant le relevé suivant', async () => {
    play([stored(1), event('ModuleStore', 2, { MarketID: CARRIER, StoredItem: '$int_hullreinforcement_size4_class2_name;' })])
    play([event('ModuleSellRemote', 3, { StorageSlot: 581, SellItem: '$int_hullreinforcement_size4_class2_name;' })])
    expect(await items()).toEqual([['hpt_slugshot_gimbal_medium', 'Wolf 359'], ['int_cargorack_size5_class1', 'Duamta']])
  })
})

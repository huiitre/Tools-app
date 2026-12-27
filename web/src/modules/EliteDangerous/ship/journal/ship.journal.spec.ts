import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import type { JournalEvent } from '@/modules/EliteDangerous/journal/journal.types'

let dispatcher: typeof import('@/modules/EliteDangerous/journal/journal.dispatcher')
let ship: ReturnType<typeof import('@/modules/EliteDangerous/ship/store/ship.store').useShipStore>

beforeEach(async () => {
  vi.resetModules()
  setActivePinia(createPinia())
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
  })
})

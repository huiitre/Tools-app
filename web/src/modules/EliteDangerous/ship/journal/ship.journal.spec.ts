import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'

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

  it('lit la cargaison du vaisseau, pas celle du SRV', () => {
    dispatcher.dispatchJournalBatch({ sessionStart: false, live: false, events: [
      { timestamp: 't', event: 'Cargo', Vessel: 'Ship', Count: 12 },
      { timestamp: 't', event: 'Cargo', Vessel: 'SRV', Count: 2 },
    ] })
    expect(ship.cargoTonnes).toBe(12)
  })
})

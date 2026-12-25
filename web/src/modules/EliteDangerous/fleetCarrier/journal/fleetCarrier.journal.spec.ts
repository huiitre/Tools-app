import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import type { JournalEvent } from '@/modules/EliteDangerous/journal/journal.types'
import type { CarrierObservation } from '../types/fleetCarrier.types'

// Événements du journal réel des 21 et 22/12/2026, réduits aux champs utiles.
const ID = 3713152768
const at = (minute: number) => `2026-12-22T21:${String(minute).padStart(2, '0')}:00Z`
const loadGame: JournalEvent = { timestamp: at(0), event: 'LoadGame', FID: 'F1', Commander: 'Test', Credits: 1 }
const stats = (fuel: number, minute: number, extra: object = {}): JournalEvent => ({
  timestamp: at(minute), event: 'CarrierStats', CarrierID: ID, CarrierType: 'FleetCarrier', Callsign: 'ABC-123', Name: 'TEST', DockingAccess: 'all',
  FuelLevel: fuel, PendingDecommission: false,
  SpaceUsage: { TotalCapacity: 25000, Cargo: 100, CargoSpaceReserved: 50, FreeSpace: 20000 },
  Finance: { CarrierBalance: 1000, AvailableBalance: 900 },
  Crew: [{ CrewRole: 'Refuel', Activated: true, Enabled: true }, { CrewRole: 'Shipyard', Activated: false }],
  ...extra,
})
const location = (system: number, minute: number, extra: object = {}): JournalEvent =>
  ({ timestamp: at(minute), event: 'CarrierLocation', CarrierType: 'FleetCarrier', CarrierID: ID, StarSystem: `S${system}`, SystemAddress: system, ...extra })
const event = (name: string, minute: number, extra: object): JournalEvent => ({ timestamp: at(minute), event: name, ...extra })

let dispatcher: typeof import('@/modules/EliteDangerous/journal/journal.dispatcher')
const observe = vi.fn()

const play = (events: JournalEvent[]) => dispatcher.dispatchJournalBatch({ sessionStart: false, live: true, events })
const last = (): CarrierObservation => observe.mock.lastCall![2]

beforeEach(async () => {
  vi.resetModules()
  observe.mockClear()
  setActivePinia(createPinia())
  dispatcher = await import('@/modules/EliteDangerous/journal/journal.dispatcher')
  const { useFleetCarrierStore } = await import('../store/fleetCarrier.store')
  vi.spyOn(useFleetCarrierStore(), 'observe').mockImplementation(observe)
  const { connectCommanderToJournal } = await import('@/modules/EliteDangerous/commander/journal/commander.journal')
  connectCommanderToJournal()
  const { connectFleetCarrierToJournal } = await import('./fleetCarrier.journal')
  connectFleetCarrierToJournal()
  play([loadGame])
})

describe('fleet carrier depuis le journal', () => {
  it('lit la banque, le tritium, la soute et les services', () => {
    play([stats(838, 1)])
    expect(observe.mock.lastCall!.slice(0, 2)).toEqual(['F1', 'Test'])
    expect(last()).toMatchObject({
      carrierId: ID, name: 'TEST', callsign: 'ABC-123',
      finance: { balance: 1000, availableBalance: 900, at: at(1) },
      fuel: { tonnes: 838, at: at(1) },
      status: { freeSpace: 20000, services: [{ role: 'Refuel', installed: true, enabled: true }, { role: 'Shipyard', installed: false, enabled: false }] },
    })
  })

  it('ignore un carrier d’escadron et un dépôt de tritium sur le carrier d’un autre', () => {
    play([stats(838, 1)])
    observe.mockClear()
    play([
      stats(5, 2, { CarrierID: 9, CarrierType: 'SquadronCarrier' }),
      location(4, 2, { CarrierID: 9, CarrierType: 'SquadronCarrier' }),
      event('CarrierDepositFuel', 3, { CarrierID: 8, Amount: 1, Total: 1 }),
    ])
    expect(observe).not.toHaveBeenCalled()
    play([event('CarrierDepositFuel', 4, { CarrierID: ID, Amount: 162, Total: 1000 })])
    expect(last().fuel).toEqual({ tonnes: 1000, at: at(4) })
  })

  it('suit la soute et son tritium entre deux relevés du jeu', async () => {
    const { useNavigationStore } = await import('@/modules/EliteDangerous/navigation/store/navigation.store')
    const dock = (marketId: number) => useNavigationStore().dock({ marketId, name: 'ABC-123', type: 'FleetCarrier', services: [] })
    const transfer = (minute: number, ...moves: [string, number, string][]) =>
      event('CargoTransfer', minute, { Transfers: moves.map(([Type, Count, Direction]) => ({ Type, Count, Direction })) })
    dock(ID)
    play([stats(838, 1), transfer(3, ['tritium', 300, 'tocarrier'], ['drones', 7, 'tocarrier'])])
    expect(last().status).toMatchObject({ cargo: 407, freeSpace: 19693, holdTritium: 300, at: at(3) })
    play([transfer(4, ['tritium', 120, 'toship']), event('MarketSell', 5, { MarketID: ID, Type: 'tritium', Count: 20 }), event('MarketBuy', 6, { MarketID: ID, Type: 'gold', Count: 10 })])
    expect(last().status).toMatchObject({ cargo: 297, freeSpace: 19803, holdTritium: 200, at: at(6) })

    // Relevé du jeu : le total est recalé, le tritium suivi reste.
    play([stats(838, 7, { SpaceUsage: { TotalCapacity: 25000, Cargo: 290, CargoSpaceReserved: 50, FreeSpace: 19810 } })])
    expect(last().status).toMatchObject({ cargo: 290, freeSpace: 19810, holdTritium: 200 })

    observe.mockClear()
    dock(8)
    play([transfer(9, ['tritium', 50, 'tocarrier']), event('MarketSell', 10, { MarketID: 8, Type: 'tritium', Count: 20 })])
    expect(observe).not.toHaveBeenCalled()
  })

  it('un virement change le solde et le disponible', () => {
    play([stats(838, 1), event('CarrierBankTransfer', 2, { CarrierID: ID, CarrierType: 'FleetCarrier', Withdraw: 300, CarrierBalance: 700 })])
    expect(last().finance).toEqual({ balance: 700, availableBalance: 600, at: at(2) })
  })

  it('garde la date d’arrivée quand le jeu répète la position', () => {
    play([location(1, 1), location(1, 30), location(2, 40)])
    expect(observe).toHaveBeenCalledTimes(2)
    expect(last().position).toMatchObject({ systemAddress: 2, systemName: 'S2', at: at(40) })
  })

  it('suit une demande de saut puis son annulation', () => {
    play([location(1, 1), event('CarrierJumpRequest', 2, { CarrierID: ID, CarrierType: 'FleetCarrier', SystemName: 'S2', SystemAddress: 2, Body: 'S2 A', DepartureTime: at(17) })])
    expect(last().jump).toEqual({ systemAddress: 2, systemName: 'S2', bodyName: 'S2 A', departsAt: at(17), cancelled: false, arrivedAt: null, at: at(2) })
    play([event('CarrierJumpCancelled', 3, { CarrierID: ID, CarrierType: 'FleetCarrier' })])
    expect(last().jump).toMatchObject({ cancelled: true, at: at(3) })
  })

  it('retient l’arrivée vécue à bord, pas celle sur le carrier d’un autre', () => {
    play([location(1, 1), event('CarrierJumpRequest', 2, { CarrierID: ID, CarrierType: 'FleetCarrier', SystemName: 'S2', SystemAddress: 2, DepartureTime: at(17) })])
    play([event('CarrierJump', 18, { MarketID: ID, StarSystem: 'S3', SystemAddress: 3 }), event('CarrierJump', 18, { MarketID: 9, StarSystem: 'S2', SystemAddress: 2 })])
    expect(last().jump!.arrivedAt).toBeNull()
    play([location(2, 17), event('CarrierJump', 18, { MarketID: ID, StarSystem: 'S2', SystemAddress: 2 })])
    expect(last().jump).toMatchObject({ arrivedAt: at(18), at: at(18) })
    expect(last().position).toMatchObject({ systemAddress: 2, at: at(17) })
  })

  it('tient la liste des vaisseaux à bord, ici ou à distance', () => {
    const remote = (id: number, extra: object) => ({ ShipID: id, ShipType: 'Python', Name: '', Value: 10, ...extra })
    play([
      stats(838, 1),
      event('Loadout', 2, { ShipID: 13, Ship: 'explorer_nx', ShipName: 'Loin', Rebuy: 1, MaxJumpRange: 1, FuelCapacity: { Main: 1, Reserve: 1 } }),
      event('StoredShips', 3, { MarketID: 1, ShipsHere: [remote(1, {})], ShipsRemote: [remote(2, { ShipMarketID: ID }), remote(3, { ShipMarketID: 5 })] }),
    ])
    expect(last().ships!.ships.map(ship => ship.shipId)).toEqual([2])
    // Transfert demandé depuis le carrier : gardé même tant qu'il voyage.
    play([
      event('ShipyardTransfer', 4, { ShipID: 3, ShipType: 'Python', ShipMarketID: 5, MarketID: ID }),
      event('StoredShips', 5, { MarketID: ID, ShipsHere: [remote(2, {})], ShipsRemote: [{ ShipID: 3, ShipType: 'Python', InTransit: true, Value: 10 }, { ShipID: 4, ShipType: 'Asp', InTransit: true }] }),
    ])
    expect(last().ships!.ships.map(ship => ship.shipId)).toEqual([2, 3])
    play([event('ShipyardSwap', 6, { ShipID: 2, ShipType: 'python', StoreOldShip: 'Explorer_NX', StoreShipID: 13, MarketID: ID })])
    expect(last().ships!.ships.map(ship => [ship.shipId, ship.name])).toEqual([[3, null], [13, 'Loin']])
    // Le vaisseau rangé était déjà listé : pas de doublon.
    play([event('ShipyardSwap', 7, { ShipID: 3, ShipType: 'python', StoreOldShip: 'Explorer_NX', StoreShipID: 13, MarketID: ID })])
    expect(last().ships!.ships.map(ship => ship.shipId)).toEqual([13])
  })
})

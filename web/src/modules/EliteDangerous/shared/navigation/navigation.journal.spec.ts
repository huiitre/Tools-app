import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import type { JournalEvent } from '../journal/journal.types'

// Événements du journal réel, réduits aux champs utiles et à quelques voisins.
const location = (name: string, id64: number, extra: object = {}): JournalEvent =>
  ({ timestamp: '2026-12-13T13:58:53Z', event: 'Location', Docked: false, StarSystem: name, SystemAddress: id64, StarPos: [-5989.09375, 74.4375, -5151.6875], Body: `${name} A`, BodyID: 1, BodyType: 'Star', ...extra })
const jump = (name: string, id64: number): JournalEvent =>
  ({ timestamp: '2026-12-13T14:21:49Z', event: 'FSDJump', Taxi: false, StarSystem: name, SystemAddress: id64, StarPos: [1, 2, 3], Body: `${name} A`, BodyID: 1, BodyType: 'Star' })
const target = (name: string, id64: number, remaining: number): JournalEvent =>
  ({ timestamp: '2026-12-13T14:21:09Z', event: 'FSDTarget', Name: name, SystemAddress: id64, StarClass: 'M', RemainingJumpsInRoute: remaining })
const approach: JournalEvent = { timestamp: 't', event: 'ApproachBody', StarSystem: 'A', SystemAddress: 1, Body: 'A B 1', BodyID: 17 }
const docked: JournalEvent = { timestamp: 't', event: 'Docked', StationName: 'Boyer City', StationType: 'Dodec', StarSystem: 'A', SystemAddress: 1, MarketID: 4389964547 }
const simple = (event: string): JournalEvent => ({ timestamp: 't', event })

let dispatcher: typeof import('../journal/journal.dispatcher')
let navigation: ReturnType<typeof import('./navigation.store').useNavigationStore>

const play = (events: JournalEvent[], live = true) => dispatcher.dispatchJournalBatch({ sessionStart: false, live, events })

beforeEach(async () => {
  vi.resetModules()
  setActivePinia(createPinia())
  dispatcher = await import('../journal/journal.dispatcher')
  const { connectNavigationToJournal } = await import('./navigation.journal')
  connectNavigationToJournal()
  navigation = (await import('./navigation.store')).useNavigationStore()
})

describe('navigation depuis le journal', () => {
  it('traduit un système au format métier', () => {
    play([location('Eafots DI-I c23-3', 898419986122)], false)
    expect(navigation.currentSystem).toEqual({ id64: 898419986122, name: 'Eafots DI-I c23-3', x: -5989.09375, y: 74.4375, z: -5151.6875 })
    expect(navigation.lastArrival).toMatchObject({ arrivedAt: '2026-12-13T13:58:53Z', live: false })
  })

  it('garde les systèmes traversés, sans doublon à la reconnexion', () => {
    play([location('A', 1), jump('B', 2), location('B', 2), jump('C', 3)])
    expect(navigation.arrivals.map(a => a.system.name)).toEqual(['A', 'B', 'C'])
  })

  it('garde la cible annoncée pendant le saut, avant l’arrivée', () => {
    play([location('A', 1), target('B', 2, 2), target('C', 3, 1), jump('B', 2)])
    expect(navigation.jumpTarget).toEqual({ id64: 3, name: 'C', starClass: 'M', remainingJumps: 1 })
  })

  it('efface la cible atteinte, une route effacée ou une cible d’avant la reconnexion', () => {
    play([target('B', 2, 1), jump('B', 2)])
    expect(navigation.jumpTarget).toBeNull()
    play([target('C', 3, 1), simple('NavRouteClear')])
    expect(navigation.jumpTarget).toBeNull()
    play([target('C', 3, 1), location('B', 2)])
    expect(navigation.jumpTarget).toBeNull()
  })

  it('suit la planète proche, jusqu’au départ ou au saut', () => {
    play([location('A', 1), approach])
    expect(navigation.nearbyBody).toEqual({ bodyId: 17, name: 'A B 1' })
    play([simple('LeaveBody')])
    expect(navigation.nearbyBody).toBeNull()
    play([approach, jump('B', 2)])
    expect(navigation.nearbyBody).toBeNull()
  })

  it('suit la station, jusqu’au départ', () => {
    play([location('A', 1), docked])
    expect(navigation.dockedStation).toEqual({ marketId: 4389964547, name: 'Boyer City', type: 'Dodec' })
    play([simple('Undocked')])
    expect(navigation.dockedStation).toBeNull()
  })

  it('retrouve planète et station à la connexion', () => {
    play([location('A', 1, { Body: 'A B 1', BodyID: 17, BodyType: 'Planet', Docked: true, StationName: 'Base', StationType: 'CraterPort', MarketID: 5 })])
    expect(navigation.nearbyBody).toEqual({ bodyId: 17, name: 'A B 1' })
    expect(navigation.dockedStation).toEqual({ marketId: 5, name: 'Base', type: 'CraterPort' })
  })

  it('repart de zéro à une nouvelle session', () => {
    play([location('A', 1), approach, docked, target('B', 2, 1)])
    dispatcher.resetJournal()
    expect([navigation.currentSystem, navigation.nearbyBody, navigation.dockedStation, navigation.jumpTarget]).toEqual([null, null, null, null])
  })
})

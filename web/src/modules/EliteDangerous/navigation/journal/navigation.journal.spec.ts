import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import type { JournalEvent } from '@/modules/EliteDangerous/journal/journal.types'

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

let dispatcher: typeof import('@/modules/EliteDangerous/journal/journal.dispatcher')
let navigation: ReturnType<typeof import('@/modules/EliteDangerous/navigation/store/navigation.store').useNavigationStore>

const play = (events: JournalEvent[], live = true) => dispatcher.dispatchJournalBatch({ sessionStart: false, live, events })

beforeEach(async () => {
  vi.resetModules()
  setActivePinia(createPinia())
  dispatcher = await import('@/modules/EliteDangerous/journal/journal.dispatcher')
  const { connectNavigationToJournal } = await import('./navigation.journal')
  connectNavigationToJournal()
  navigation = (await import('@/modules/EliteDangerous/navigation/store/navigation.store')).useNavigationStore()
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
    expect(navigation.dockedStation).toEqual({ marketId: 4389964547, name: 'Boyer City', type: 'Dodec', services: [] })
    play([simple('Undocked')])
    expect(navigation.dockedStation).toBeNull()
  })

  it('quitte la station en navette, même si le vaisseau y reste', () => {
    const boarding = (event: string, extra: object): JournalEvent => ({ timestamp: 't', event, Taxi: false, Multicrew: false, StationName: 'Boyer City', StationType: 'Dodec', MarketID: 4389964547, ...extra })
    play([location('A', 1), docked, boarding('Disembark', {}), boarding('Embark', {})])
    expect(navigation.dockedStation?.marketId).toBe(4389964547)
    play([boarding('Disembark', {}), boarding('Embark', { Taxi: true })])
    expect(navigation.dockedStation).toBeNull()
    play([boarding('Disembark', { Taxi: true, StationName: 'Autre', MarketID: 9 })])
    expect(navigation.dockedStation).toEqual({ marketId: 9, name: 'Autre', type: 'Dodec', services: [] })
  })

  it('retrouve la station d’un commandant à pied à la connexion', () => {
    play([location('A', 1, { OnFoot: true, StationName: 'Base', StationType: 'FleetCarrier', MarketID: 5 })])
    expect(navigation.dockedStation?.marketId).toBe(5)
  })

  it('retrouve planète et station à la connexion', () => {
    play([location('A', 1, { Body: 'A B 1', BodyID: 17, BodyType: 'Planet', Docked: true, StationName: 'Base', StationType: 'CraterPort', MarketID: 5 })])
    expect(navigation.nearbyBody).toEqual({ bodyId: 17, name: 'A B 1' })
    expect(navigation.dockedStation).toEqual({ marketId: 5, name: 'Base', type: 'CraterPort', services: [] })
  })

  it('repart de zéro à une nouvelle session', () => {
    play([location('A', 1), approach, docked, target('B', 2, 1)])
    dispatcher.resetJournal()
    expect([navigation.currentSystem, navigation.nearbyBody, navigation.dockedStation, navigation.jumpTarget]).toEqual([null, null, null, null])
  })
})

describe('route tracée et prochain saut', () => {
  const routeFile = (...systems: Array<[string, number, string]>): JournalEvent =>
    ({ timestamp: 't', event: 'NavRoute', Route: systems.map(([name, id64, starClass]) => ({ StarSystem: name, SystemAddress: id64, StarPos: [0, 0, 0], StarClass: starClass })) })

  it('combine la cible du journal et NavRoute.json', () => {
    dispatcher.dispatchGameStateFile({ name: 'NavRoute.json', content: routeFile(['A', 1, 'K'], ['B', 2, 'DA'], ['C', 3, 'M']) })
    play([location('A', 1), target('B', 2, 2)])
    expect(navigation.nextJump).toMatchObject({ name: 'B', remainingJumps: 2, destination: 'C', isLastJump: false })
  })

  it('oublie la route effacée dans le jeu', () => {
    dispatcher.dispatchGameStateFile({ name: 'NavRoute.json', content: routeFile(['A', 1, 'K'], ['B', 2, 'M']) })
    dispatcher.dispatchGameStateFile({ name: 'NavRoute.json', content: { timestamp: 't', event: 'NavRouteClear', Route: [] } })
    expect(navigation.plottedRoute).toBeNull()
  })
})

describe('saut en cours et carte galactique', () => {
  const startJump = (type: string): JournalEvent => ({ timestamp: '2026-12-13T14:21:30Z', event: 'StartJump', JumpType: type, StarSystem: 'B', SystemAddress: 2, StarClass: 'M' })
  const status = (timestamp: string, flags: number, guiFocus = 0): JournalEvent => ({ timestamp, event: 'Status', Flags: flags, GuiFocus: guiFocus })

  it("suit le saut vers un autre système jusqu'à l'arrivée, pas la charge vers le supercruise", () => {
    play([location('A', 1), startJump('Supercruise')])
    expect(navigation.jumpStartedAt).toBeNull()
    play([startJump('Hyperspace')])
    expect(navigation.jumpStartedAt).toBe('2026-12-13T14:21:30Z')
    play([jump('B', 2)])
    expect(navigation.jumpStartedAt).toBeNull()
  })

  it('garde le système du saut en cours quand le jeu sélectionne le suivant pendant le tunnel', () => {
    play([location('A', 1), target('B', 2, 2), startJump('Hyperspace'), target('C', 3, 1)])
    expect(navigation.nextJump?.name).toBe('B')
    play([jump('B', 2)])
    expect(navigation.nextJump?.name).toBe('C')
  })

  it('oublie le saut annulé, mais pas sur un Status.json antérieur au début du saut', () => {
    play([location('A', 1), startJump('Hyperspace')])
    dispatcher.dispatchGameStateFile({ name: 'Status.json', content: status('2026-12-13T14:21:29Z', 0) })
    expect(navigation.jumpStartedAt).not.toBeNull()
    dispatcher.dispatchGameStateFile({ name: 'Status.json', content: status('2026-12-13T14:21:31Z', 1 << 17) })
    expect(navigation.jumpStartedAt).not.toBeNull()
    dispatcher.dispatchGameStateFile({ name: 'Status.json', content: status('2026-12-13T14:21:33Z', 0) })
    expect(navigation.jumpStartedAt).toBeNull()
  })

  it('sait quand la carte galactique est ouverte', () => {
    dispatcher.dispatchGameStateFile({ name: 'Status.json', content: status('t', 0, 6) })
    expect(navigation.galaxyMapOpen).toBe(true)
    dispatcher.dispatchGameStateFile({ name: 'Status.json', content: status('t', 0, 0) })
    expect(navigation.galaxyMapOpen).toBe(false)
  })
})

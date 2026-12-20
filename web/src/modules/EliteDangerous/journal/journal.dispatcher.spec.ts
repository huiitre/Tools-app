import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { JournalEvent } from './journal.types'

const jump = (system: string): JournalEvent => ({ timestamp: 't', event: 'FSDJump', StarSystem: system })

// Module rechargé à chaque test : abonnés et session vivent au niveau du module.
let dispatcher: typeof import('./journal.dispatcher')

beforeEach(async () => {
  vi.resetModules()
  dispatcher = await import('./journal.dispatcher')
})

function recorder() {
  const received: string[] = []
  return {
    received,
    subscriber: {
      onReset: () => { received.push('reset') },
      handlers: { FSDJump: (event: JournalEvent, live: boolean) => { received.push(`${event.StarSystem} ${live ? 'direct' : 'relu'}`) } },
    },
  }
}

describe('distributeur du journal', () => {
  it('ne livre que les types demandés, en distinguant relecture et direct', () => {
    const { received, subscriber } = recorder()
    dispatcher.subscribeJournal(subscriber)
    dispatcher.dispatchJournalBatch({ sessionStart: true, live: false, events: [jump('A'), { timestamp: 't', event: 'Music' }] })
    dispatcher.dispatchJournalBatch({ sessionStart: false, live: true, events: [jump('B')] })
    expect(received).toEqual(['reset', 'A relu', 'B direct'])
  })

  it('signale la fin de la relecture de l\'historique, pas après un lot en direct', () => {
    const { received, subscriber } = recorder()
    dispatcher.subscribeJournal({ ...subscriber, onHistoryLoaded: () => { received.push('historique') } })
    dispatcher.dispatchJournalBatch({ sessionStart: true, live: false, events: [jump('A')] })
    dispatcher.dispatchJournalBatch({ sessionStart: false, live: true, events: [jump('B')] })
    expect(received).toEqual(['reset', 'A relu', 'historique', 'B direct'])
  })

  it('rejoue la session en cours à un abonné tardif, jamais comme du direct', () => {
    dispatcher.dispatchJournalBatch({ sessionStart: true, live: true, events: [jump('Ancien')] })
    dispatcher.dispatchJournalBatch({ sessionStart: true, live: true, events: [jump('A')] })
    const { received, subscriber } = recorder()
    dispatcher.subscribeJournal(subscriber)
    expect(received).toEqual(['A relu'])
  })

  it("un abonné en erreur n'empêche pas les autres", () => {
    const error = vi.spyOn(console, 'error').mockImplementation(() => {})
    dispatcher.subscribeJournal({ onReset: () => {}, handlers: { FSDJump: () => { throw new Error('raté') } } })
    const { received, subscriber } = recorder()
    dispatcher.subscribeJournal(subscriber)
    dispatcher.dispatchJournalBatch({ sessionStart: false, live: true, events: [jump('A')] })
    expect(received).toEqual(['A direct'])
    error.mockRestore()
  })
})

describe("fichiers d'état", () => {
  const status = (fuel: number): JournalEvent => ({ timestamp: 't', event: 'Status', Fuel: { FuelMain: fuel } })

  it('livre la dernière version à un abonné tardif, puis chaque réécriture', () => {
    const received: string[] = []
    const subscriber = {
      onReset: () => { received.push('reset') },
      handlers: {},
      stateFiles: { 'Status.json': (event: JournalEvent, live: boolean) => { received.push(`${(event.Fuel as { FuelMain: number }).FuelMain} ${live ? 'direct' : 'relu'}`) } },
    }
    dispatcher.dispatchGameStateFile({ name: 'Status.json', content: status(10) })
    dispatcher.dispatchGameStateFile({ name: 'Status.json', content: status(9) })
    dispatcher.subscribeJournal(subscriber)
    dispatcher.dispatchGameStateFile({ name: 'Status.json', content: status(8) })
    dispatcher.dispatchGameStateFile({ name: 'Cargo.json', content: status(0) })

    expect(received).toEqual(['9 relu', '8 direct'])
  })

  it('oublie les fichiers au changement de dossier', () => {
    dispatcher.dispatchGameStateFile({ name: 'Status.json', content: status(10) })
    dispatcher.resetJournal()
    const received: number[] = []
    dispatcher.subscribeJournal({ onReset: () => {}, handlers: {}, stateFiles: { 'Status.json': () => { received.push(1) } } })

    expect(received).toEqual([])
  })
})

describe("fichiers d'état au relancement du jeu", () => {
  it('les relivre après la remise à zéro : le jeu ne les réécrit pas forcément', () => {
    const received: string[] = []
    dispatcher.subscribeJournal({
      onReset: () => { received.push('reset') },
      handlers: {},
      stateFiles: { 'NavRoute.json': (_, live) => { received.push(`route ${live ? 'direct' : 'relu'}`) } },
    })
    dispatcher.dispatchGameStateFile({ name: 'NavRoute.json', content: { timestamp: 't', event: 'NavRoute' } })
    dispatcher.dispatchJournalBatch({ sessionStart: true, live: true, events: [] })

    expect(received).toEqual(['route direct', 'reset', 'route relu'])
  })
})

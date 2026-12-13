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

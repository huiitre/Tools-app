import { beforeEach, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import { dispatchJournalBatch } from '@/modules/EliteDangerous/journal/journal.dispatcher'
import type { JournalEvent } from '@/modules/EliteDangerous/journal/journal.types'
import { connectNavigationToJournal } from '@/modules/EliteDangerous/navigation/journal/navigation.journal'
import { useMaterialTradersStore } from '../store/materialTraders.store'
import { connectMaterialTradersToJournal } from './materialTraders.journal'

const fetchNearestTraders = vi.fn()
vi.mock('../fetch/engineering.fetch', () => ({ fetchNearestTraders: (...args: unknown[]) => fetchNearestTraders(...args) }))

const jump = (id: number): JournalEvent =>
  ({ timestamp: '2026-12-27T12:00:00Z', event: 'FSDJump', StarSystem: `S${id}`, SystemAddress: id, StarPos: [id, 0, 0] }) as JournalEvent

beforeEach(() => {
  setActivePinia(createPinia())
})

it('cherche une fois au lancement, puis à chaque saut, et ignore une réponse dépassée', async () => {
  fetchNearestTraders.mockResolvedValue({ data: [] })
  connectNavigationToJournal()
  connectMaterialTradersToJournal()

  dispatchJournalBatch({ sessionStart: true, live: false, events: [jump(1), jump(2)] } as never)
  expect(fetchNearestTraders.mock.calls.map(([from]) => from.x)).toEqual([2])

  let answerSlowly: (value: unknown) => void = () => undefined
  fetchNearestTraders.mockReturnValueOnce(new Promise((resolve) => { answerSlowly = resolve }))
  fetchNearestTraders.mockResolvedValueOnce({ data: [{ system: 'récent' }] })
  dispatchJournalBatch({ sessionStart: false, live: true, events: [jump(3), jump(4)] } as never)
  answerSlowly({ data: [{ system: 'dépassé' }] })
  await new Promise(resolve => setTimeout(resolve))

  expect(fetchNearestTraders).toHaveBeenCalledTimes(3)
  expect(useMaterialTradersStore().traders).toEqual([{ system: 'récent' }])
})

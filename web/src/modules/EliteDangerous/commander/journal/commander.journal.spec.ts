import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import type { JournalEvent } from '@/modules/EliteDangerous/journal/journal.types'

let dispatcher: typeof import('@/modules/EliteDangerous/journal/journal.dispatcher')
let store: ReturnType<typeof import('@/modules/EliteDangerous/commander/store/commander.store').useCommanderStore>

beforeEach(async () => {
  vi.resetModules()
  setActivePinia(createPinia())
  dispatcher = await import('@/modules/EliteDangerous/journal/journal.dispatcher')
  const { connectCommanderToJournal } = await import('./commander.journal')
  connectCommanderToJournal()
  store = (await import('@/modules/EliteDangerous/commander/store/commander.store')).useCommanderStore()
})

const events = (...list: JournalEvent[]) => dispatcher.dispatchJournalBatch({ sessionStart: false, live: false, events: list })
const status = (timestamp: string, Balance: number) => dispatcher.dispatchGameStateFile({ name: 'Status.json', content: { timestamp, event: 'Status', Balance } })

const login = (fid: string, name: string, at: string, credits: number) => events(
  { timestamp: at, event: 'Commander', FID: fid, Name: name },
  { timestamp: at, event: 'LoadGame', FID: fid, Commander: name, GameMode: 'Solo', Credits: credits },
)

describe('commandant', () => {
  it('lit le nom, le mode de jeu et les crédits au chargement de la partie', () => {
    login('F1', 'huiitre', '2026-12-20T10:00:00Z', 1000)
    expect(store.commander).toMatchObject({ fid: 'F1', name: 'huiitre', gameMode: 'Solo', credits: 1000 })
  })

  it('suit le solde de Status.json pendant la partie', () => {
    login('F1', 'huiitre', '2026-12-20T10:00:00Z', 1000)
    status('2026-12-20T10:05:00Z', 81_014_000)
    expect(store.commander?.credits).toBe(81_014_000)
  })

  it('garde le solde de Status.json quand Tools démarre en pleine partie', () => {
    status('2026-12-25T19:50:00Z', 4_448_193_342)
    dispatcher.dispatchJournalBatch({ sessionStart: true, live: false, events: [
      { timestamp: '2026-12-25T18:19:27Z', event: 'LoadGame', FID: 'F1', Commander: 'huiitre', GameMode: 'Solo', Credits: 2_790_265_070 },
    ] })
    expect(store.commander?.credits).toBe(4_448_193_342)
  })

  it('ignore un Status.json antérieur au chargement : il appartient au commandant précédent', () => {
    login('F1', 'huiitre', '2026-12-20T10:00:00Z', 1000)
    login('F2', 'autre', '2026-12-20T11:00:00Z', 50)
    status('2026-12-20T10:30:00Z', 999_999)
    expect(store.commander).toMatchObject({ fid: 'F2', name: 'autre', credits: 50 })
  })

  it('ignore le solde tant qu\'aucun commandant n\'est connu', () => {
    status('2026-12-20T10:30:00Z', 999_999)
    expect(store.commander).toBeNull()
  })
})

describe('rangs', () => {
  it('assemble Rank et Progress, puis repart de 0 % à une promotion', () => {
    login('F1', 'huiitre', '2026-12-20T10:00:00Z', 1000)
    events(
      { timestamp: 't', event: 'Rank', Combat: 1, Trade: 8, Explore: 7, Soldier: 0, Exobiologist: 7, Empire: 12, Federation: 0, CQC: 0 },
      { timestamp: 't', event: 'Progress', Combat: 63, Trade: 0, Explore: 99, Soldier: 0, Exobiologist: 24, Empire: 18, Federation: 100, CQC: 0 },
    )
    expect(store.commander?.ranks.find(item => item.kind === 'Explore')).toEqual({ kind: 'Explore', rank: 7, progress: 99 })

    events({ timestamp: 't', event: 'Promotion', Explore: 8 })
    expect(store.commander?.ranks.find(item => item.kind === 'Explore')).toEqual({ kind: 'Explore', rank: 8, progress: 0 })
    expect(store.commander?.ranks.find(item => item.kind === 'Exobiologist')?.rank).toBe(7)
  })
})

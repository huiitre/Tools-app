import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import type { CommanderShip } from '../types/engineering.types'

const record = vi.fn()
vi.mock('../fetch/engineering.fetch', () => ({ recordEngineeringState: (...args: unknown[]) => record(...args) }))
vi.mock('@/modules/Auth/auth.store', () => ({ useAuthStore: () => ({ hasModuleAccess: () => true }) }))

const ship = (modules: CommanderShip['modules'], at: string, ident: string | null = null): CommanderShip =>
  ({ shipId: 11, type: 'type9', name: null, ident, modules, at })

beforeEach(() => {
  vi.useFakeTimers()
  record.mockReset().mockResolvedValue({ data: { commanderFid: 'F1' } })
  setActivePinia(createPinia())
})

describe('envoi de l’état d’ingénierie', () => {
  it('garde l’équipement en attente quand le vaisseau est revu au hangar', async () => {
    const { useEngineeringStore } = await import('./engineering.store')
    const store = useEngineeringStore()
    const modules = [{ slot: 'Armour', item: 'type9_armour_grade1', engineering: null }]

    store.observe('F1', 'Test', { ships: [ship(modules, '2026-12-21T17:43:55Z', 'HU-09T')] })
    store.observe('F1', 'Test', { ships: [ship(null, '2026-12-21T18:00:00Z')] })
    await vi.runAllTimersAsync()

    expect(record.mock.lastCall![2].ships).toEqual([ship(modules, '2026-12-21T18:00:00Z', 'HU-09T')])
  })

  it('garde le relevé de soute le plus récent, même arrivé en premier', async () => {
    const { useEngineeringStore } = await import('./engineering.store')
    const store = useEngineeringStore()
    const recent = { items: [], at: '2026-12-27T14:18:00Z' }

    store.observe('F1', 'Test', { cargo: recent })
    store.observe('F1', 'Test', { cargo: { items: [{ symbol: 'gold', count: 2 }], at: '2026-12-27T14:17:00Z' } })
    await vi.runAllTimersAsync()

    expect(record.mock.lastCall![2].cargo).toEqual(recent)
  })
})

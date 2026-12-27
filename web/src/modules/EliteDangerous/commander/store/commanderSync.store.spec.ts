import { beforeEach, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import { useFleetStore } from '@/modules/EliteDangerous/ship/store/fleet.store'
import type { CommanderShip } from '@/modules/EliteDangerous/ship/types/ship.types'
import { useCommanderStore } from './commander.store'
import { useCommanderSyncStore } from './commanderSync.store'
import { useEngineersStore } from './engineers.store'

const record = vi.fn()
const profiles = vi.fn()
vi.mock('../fetch/commander.fetch', () => ({
  recordCommanderState: (...args: unknown[]) => record(...args),
  fetchCommanderProfiles: () => profiles(),
}))
vi.mock('@/modules/Auth/auth.store', () => ({ useAuthStore: () => ({ hasModuleAccess: () => true }) }))

const ship = (modules: CommanderShip['modules'], at: string, ident: string | null = null): CommanderShip =>
  ({ shipId: 11, type: 'type9', name: null, ident, modules, at })
const profile = (commanderFid: string, shipId: number, rank: number) => ({
  commanderFid, commanderName: '', ships: [{ shipId }], engineers: { engineers: [{ engineerId: 1, name: 'Hera Tani', rank }], at: '2026-12-27T14:00:00Z' },
})

beforeEach(() => {
  vi.useFakeTimers()
  setActivePinia(createPinia())
  record.mockReset().mockResolvedValue({})
  profiles.mockReset().mockResolvedValue({ data: [profile('F2', 2, 1), profile('F1', 1, 3)] })
})

it('garde l’équipement en attente quand le vaisseau est revu au hangar, puis relit la flotte et les rangs', async () => {
  useCommanderStore().setCommander('F1', 'Test', 't')
  const sync = useCommanderSyncStore()
  const modules = [{ slot: 'Armour', item: 'type9_armour_grade1', engineering: null }]
  sync.observe({ ships: [ship(modules, '2026-12-21T17:43:55Z', 'HU-09T')] })
  sync.observe({ ships: [ship(null, '2026-12-21T18:00:00Z')] })
  await vi.runAllTimersAsync()

  expect(record).toHaveBeenCalledTimes(1)
  expect(record.mock.lastCall!.slice(0, 2)).toEqual(['F1', 'Test'])
  expect(record.mock.lastCall![2].ships).toEqual([ship(modules, '2026-12-21T18:00:00Z', 'HU-09T')])
  expect(sync.saved).toBe(1)
  expect(useFleetStore().ships.map(owned => owned.shipId)).toEqual([1])
  expect(useEngineersStore().engineers[0].rank).toBe(3)
})

it('montre le commandant en jeu, sinon le dernier enregistré, puis plus rien une fois déconnecté', async () => {
  const sync = useCommanderSyncStore()
  const commander = useCommanderStore()
  await sync.loadProfiles()
  expect(useFleetStore().ships[0].shipId).toBe(2)
  commander.setCommander('F1', 'Test', 't')
  expect(useFleetStore().ships[0].shipId).toBe(1)

  commander.reset()
  const late = sync.loadProfiles()
  sync.clear()
  await late
  expect(commander.shownFid).toBeNull()
  expect(useFleetStore().fleet).toBeNull()
  expect(useEngineersStore().of('F1')).toBeNull()
})

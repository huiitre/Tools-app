import { beforeEach, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import type { OverlayState, OverlaySubscriber } from '@/modules/Core/Overlay/types/overlay.types'

const KEY = 'overlay-open:elite-missions'
const storage = new Map<string, string>()
vi.stubGlobal('localStorage', {
  getItem: (key: string) => storage.get(key) ?? null,
  setItem: (key: string, value: string) => { storage.set(key, value) },
  removeItem: (key: string) => { storage.delete(key) },
})

let overlay: OverlaySubscriber
// Ids des missions affichées ; null : fenêtre fermée.
let shown: number[] | null = null
const show = async (state: OverlayState) => { shown = (state.props!.missions as { id: number }[]).map(mission => mission.id) }
vi.mock('@/modules/Core/Overlay/services/overlay.service', () => ({
  openOverlay: (state: OverlayState) => show(state),
  updateOverlay: (_id: string, state: OverlayState) => show(state),
  closeOverlay: async () => { shown = null },
  subscribeOverlay: (_id: string, subscriber: OverlaySubscriber) => { overlay = subscriber },
}))

const mission = (id: number) => ({ id, title: '', faction: null, destination: null, expiresAt: null, reward: null, targets: null, cargo: null, readyToTurnIn: false })

// Recharge les modules : même effet qu'un lancement de Tools.
async function launch(...ids: number[]) {
  vi.resetModules()
  shown = null
  setActivePinia(createPinia())
  const { useCommanderStore } = await import('@/modules/EliteDangerous/commander/store/commander.store')
  const { useMissionsStore } = await import('../store/missions.store')
  const { useMissionFilterStore } = await import('../store/missionFilter.store')
  const bridge = await import('./missionsOverlay.bridge')
  useCommanderStore().setCommander('F1', 'Test', 't')
  ids.forEach(id => useMissionsStore().accept(mission(id)))
  return { bridge, missions: useMissionsStore(), filter: useMissionFilterStore() }
}

beforeEach(() => storage.clear())

it('montre les missions cochées, disparaît sans aucune et revient avec la suivante', async () => {
  const { bridge, missions, filter } = await launch(1, 2)
  bridge.toggleMissionsOverlay()
  await vi.waitFor(() => expect(shown).toEqual([1, 2]))
  filter.toggle(1)
  await vi.waitFor(() => expect(shown).toEqual([2]))
  filter.toggle(2)
  await vi.waitFor(() => expect(shown).toBeNull())
  missions.accept(mission(3))
  await vi.waitFor(() => expect(shown).toEqual([3]))
  bridge.toggleMissionsOverlay()
  await vi.waitFor(() => expect(shown).toBeNull())
  expect(storage.has(KEY)).toBe(false)
})

it("se rouvre au lancement suivant, sauf fermé par sa croix", async () => {
  const before = await launch(1)
  before.bridge.toggleMissionsOverlay()
  await vi.waitFor(() => expect(shown).toEqual([1]))
  overlay.onClosed(false)

  const after = await launch(1)
  after.bridge.restoreMissionsOverlay()
  await vi.waitFor(() => expect(shown).toEqual([1]))
  overlay.onClosed(true)
  expect(after.filter.overlayShown).toBe(false)
  expect(storage.has(KEY)).toBe(false)
})

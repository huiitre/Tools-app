import { beforeEach, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import type { OverlayState, OverlaySubscriber } from '@/modules/Core/Overlay/types/overlay.types'

const KEY = 'overlay-open:elite-shopping-list'
const storage = new Map<string, string>()
vi.stubGlobal('localStorage', {
  getItem: (key: string) => storage.get(key) ?? null,
  setItem: (key: string, value: string) => { storage.set(key, value) },
  removeItem: (key: string) => { storage.delete(key) },
})

let overlay: OverlaySubscriber
const shown: OverlayState[] = []
vi.mock('@/modules/Core/Overlay/services/overlay.service', () => ({
  openOverlay: async (state: OverlayState) => { shown.push(state) },
  updateOverlay: async (_id: string, state: OverlayState) => { shown.push(state) },
  closeOverlay: async () => undefined,
  subscribeOverlay: (_id: string, subscriber: OverlaySubscriber) => { overlay = subscriber },
}))
vi.mock('@/services/toast', () => ({ default: { error: () => undefined } }))
const fetchShoppingLists = vi.fn()
vi.mock('../fetch/engineering.fetch', () => ({
  fetchShoppingLists: (...args: unknown[]) => fetchShoppingLists(...args),
  fetchNearestTraders: async () => ({ data: [] }),
}))

const caspian = { shipId: 13, buildId: null, label: 'Caspian Explorer' }
const list = (lineCount: number) => ({
  commanderFid: 'F1', stockAt: 't', trades: [], crafts: [], lines: Array(lineCount).fill({}), materials: [{ symbol: 'fer', missing: 1, uncovered: 1 }],
})

// Recharge les modules : même effet qu'un lancement de Tools ou qu'un rafraîchissement.
async function launch() {
  vi.resetModules()
  setActivePinia(createPinia())
  const bridge = await import('./shoppingListOverlay.bridge')
  const { useShoppingListStore } = await import('../store/shoppingList.store')
  return { bridge, shopping: useShoppingListStore() }
}

beforeEach(() => {
  storage.clear()
  shown.length = 0
  fetchShoppingLists.mockReset().mockResolvedValue({ data: [list(1)] })
})

it("suit l'onglet choisi hors de la page, et rouvre sur lui au lancement suivant", async () => {
  const before = await launch()
  before.bridge.toggleShoppingListOverlay()
  await vi.waitFor(() => expect(shown.at(-1)?.title).toBe('Courses · Tout'))
  before.shopping.filter = caspian
  await vi.waitFor(() => expect(shown.at(-1)?.title).toBe('Courses · Caspian Explorer'))
  expect(fetchShoppingLists).toHaveBeenLastCalledWith(13, null)
  overlay.onClosed(false)

  const after = await launch()
  after.bridge.restoreShoppingListOverlay()
  expect(after.shopping.filter).toEqual(caspian)
  await vi.waitFor(() => expect(fetchShoppingLists).toHaveBeenCalledTimes(3))

  // Croix de l'overlay : il ne reviendra pas.
  await vi.waitFor(() => expect(shown).not.toHaveLength(0))
  overlay.onClosed(true)
  expect(storage.has(KEY)).toBe(false)
  expect(after.shopping.overlayShown).toBe(false)
})

it("revient à « Tout » quand l'onglet n'a plus aucune ligne", async () => {
  fetchShoppingLists.mockResolvedValueOnce({ data: [list(0)] })
  const { bridge, shopping } = await launch()
  shopping.filter = caspian
  bridge.toggleShoppingListOverlay()
  await vi.waitFor(() => expect(shopping.unfiltered).toBe(true))
  await vi.waitFor(() => expect(shopping.lists).toHaveLength(1))
  expect(fetchShoppingLists).toHaveBeenLastCalledWith(null, null)
})

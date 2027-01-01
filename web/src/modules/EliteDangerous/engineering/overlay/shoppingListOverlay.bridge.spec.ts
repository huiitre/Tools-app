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
  fetchEngineerPlans: async () => ({ data: [] }),
  fetchNearestTraders: async () => ({ data: [] }),
}))

vi.mock('@/modules/EliteDangerous/commander/fetch/commander.fetch', () => ({
  fetchCommanderProfiles: async () => ({ data: [{ commanderFid: 'F1', commanderName: '', engineers: null, ships: [{ shipId: 13, type: 'explorer_nx' }] }] }),
}))
let buildName = 'Minage'
vi.mock('../fetch/outfitting.fetch', () => ({
  fetchShipOffers: async () => ({ data: [] }),
  fetchShipBuilds: async () => ({ data: [{ id: 7, name: buildName }] }),
}))

const caspian = { shipId: 13, buildId: null }
const list = (lineCount: number, commanderFid = 'F1') => ({
  commanderFid, stockAt: 't', trades: [], crafts: [], lines: Array(lineCount).fill({}), materials: [{ symbol: 'fer', missing: 1, uncovered: 1 }],
})

// Recharge les modules : même effet qu'un lancement de Tools ou qu'un rafraîchissement.
async function launch() {
  vi.resetModules()
  const { setGameTexts } = await import('@/modules/EliteDangerous/gameTexts/gameText')
  setGameTexts({ 'ship.explorer_nx': 'Caspian Explorer' })
  setActivePinia(createPinia())
  const bridge = await import('./shoppingListOverlay.bridge')
  const { useEngineeringViewStore } = await import('../store/engineeringView.store')
  const { useShoppingListStore } = await import('../store/shoppingList.store')
  return { bridge, view: useEngineeringViewStore(), shopping: useShoppingListStore() }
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
  before.view.shoppingFilter = caspian
  await vi.waitFor(() => expect(shown.at(-1)?.title).toBe('Courses · Caspian Explorer'))
  await vi.waitFor(() => expect(fetchShoppingLists).toHaveBeenLastCalledWith(13, null))
  overlay.onClosed(false)

  const after = await launch()
  after.bridge.restoreShoppingListOverlay()
  expect(after.view.shoppingFilter).toEqual(caspian)
  await vi.waitFor(() => expect(fetchShoppingLists).toHaveBeenCalledTimes(3))

  // Croix de l'overlay : il ne reviendra pas.
  await vi.waitFor(() => expect(shown).not.toHaveLength(0))
  overlay.onClosed(true)
  expect(storage.has(KEY)).toBe(false)
  expect(after.view.shoppingOverlayShown).toBe(false)
})

it("revient à « Tout » quand l'onglet n'a plus aucune ligne", async () => {
  fetchShoppingLists.mockResolvedValueOnce({ data: [list(0)] })
  const { bridge, view, shopping } = await launch()
  view.shoppingFilter = caspian
  bridge.toggleShoppingListOverlay()
  await vi.waitFor(() => expect(view.unfiltered).toBe(true))
  await vi.waitFor(() => expect(shopping.list).not.toBeNull())
  expect(fetchShoppingLists).toHaveBeenLastCalledWith(null, null)
})

it("masque les échanges depuis l'overlay, et s'en souvient au lancement suivant", async () => {
  const before = await launch()
  before.bridge.toggleShoppingListOverlay()
  await vi.waitFor(() => expect(shown.at(-1)?.props?.tradesShown).toBe(true))
  overlay.onEvent('toggle-trades', undefined)
  await vi.waitFor(() => expect(shown.at(-1)?.props?.tradesShown).toBe(false))
  overlay.onClosed(false)

  const after = await launch()
  after.bridge.restoreShoppingListOverlay()
  await vi.waitFor(() => expect(shown.at(-1)?.props?.tradesShown).toBe(false))
  expect(after.view.overlayTradesShown).toBe(false)
})

it("masque le reste à trouver sans toucher aux échanges, et s'en souvient au lancement suivant", async () => {
  const before = await launch()
  before.bridge.toggleShoppingListOverlay()
  await vi.waitFor(() => expect(shown.at(-1)?.props?.toFindShown).toBe(true))
  overlay.onEvent('toggle-to-find', undefined)
  await vi.waitFor(() => expect(shown.at(-1)?.props?.toFindShown).toBe(false))
  expect(shown.at(-1)?.props?.tradesShown).toBe(true)
  overlay.onClosed(false)

  const after = await launch()
  after.bridge.restoreShoppingListOverlay()
  await vi.waitFor(() => expect(shown.at(-1)?.props?.toFindShown).toBe(false))
  expect(after.view.overlayTradesShown).toBe(true)
})

it('nomme le projet comme il s’appelle maintenant, même retenu sous un ancien nom', async () => {
  storage.set(KEY, JSON.stringify({ shipId: null, buildId: 7, label: 'Projet Ancien nom' }))
  buildName = 'Minage laser'
  const { bridge } = await launch()
  bridge.restoreShoppingListOverlay()
  await vi.waitFor(() => expect(shown.at(-1)?.title).toBe('Courses · Projet Minage laser'))
})

it('montre la liste du commandant en jeu, pas celle du dernier enregistré', async () => {
  fetchShoppingLists.mockResolvedValue({ data: [list(1, 'F2'), list(2)] })
  const { bridge, shopping } = await launch()
  const { useCommanderStore } = await import('@/modules/EliteDangerous/commander/store/commander.store')
  useCommanderStore().setCommander('F1', 'Test', 't')
  bridge.toggleShoppingListOverlay()
  await vi.waitFor(() => expect(shopping.list?.lines).toHaveLength(2))
})

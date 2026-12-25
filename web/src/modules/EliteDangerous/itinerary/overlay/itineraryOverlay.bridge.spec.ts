import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import type { OverlaySubscriber } from '@/modules/Core/Overlay/types/overlay.types'
import type { ItineraryDetail } from '../types/itinerary.types'

const KEY = 'overlay-open:elite-itinerary'
const storage = new Map<string, string>()
vi.stubGlobal('localStorage', {
  getItem: (key: string) => storage.get(key) ?? null,
  setItem: (key: string, value: string) => { storage.set(key, value) },
  removeItem: (key: string) => { storage.delete(key) },
})

let overlay: OverlaySubscriber
const openOverlay = vi.fn(async () => undefined)
vi.mock('@/modules/Core/Overlay/services/overlay.service', () => ({
  openOverlay: () => openOverlay(),
  updateOverlay: async () => undefined,
  closeOverlay: async () => undefined,
  subscribeOverlay: (_id: string, subscriber: OverlaySubscriber) => { overlay = subscriber },
}))
vi.mock('@/ui/picoTheme', () => ({ onPicoThemeLoaded: () => undefined, readPicoAccent: () => ({ background: '#000', text: '#fff' }) }))
vi.mock('@/services/toast', () => ({ default: { error: () => undefined } }))
const fetchItinerary = vi.fn()
vi.mock('../fetch/itinerary.fetch', () => ({ fetchItinerary: (id: string) => fetchItinerary(id) }))

const detail = { id: 'r1', name: 'Route', currentSystemIndex: 0, currentBodiesDone: [], updatedAt: '', routeData: '{"parameters":{},"result":[]}' } as unknown as ItineraryDetail

// Recharge les modules : même effet qu'un lancement de Tools ou qu'un rafraîchissement.
async function launch() {
  vi.resetModules()
  setActivePinia(createPinia())
  const bridge = await import('./itineraryOverlay.bridge')
  const { useItineraryStore } = await import('../store/itinerary.store')
  return { bridge, store: useItineraryStore() }
}

beforeEach(() => {
  storage.clear()
  openOverlay.mockClear()
  fetchItinerary.mockReset().mockResolvedValue({ data: detail })
})

describe("réouverture de l'overlay de l'itinéraire", () => {
  it('rouvre et reprend le suivi de l’itinéraire laissé ouvert, même fermé avec Tools', async () => {
    const before = await launch()
    before.bridge.startItineraryOverlay()
    before.store.displayItinerary({ ...detail, parsedRouteData: { parameters: {}, result: [] } } as ItineraryDetail)
    await vi.waitFor(() => expect(openOverlay).toHaveBeenCalledTimes(1))
    overlay.onClosed(false)
    expect(storage.get(KEY)).toBe('r1')

    const after = await launch()
    await after.bridge.restoreItineraryOverlay()
    await vi.waitFor(() => expect(openOverlay).toHaveBeenCalledTimes(2))
    expect(after.store.displayedItinerary?.id).toBe('r1')
    expect(after.store.isTracked('r1')).toBe(true)

    // Croix de l'overlay : il ne reviendra pas.
    overlay.onClosed(true)
    expect(storage.has(KEY)).toBe(false)
  })

  it('n’ouvre rien si l’itinéraire a été supprimé', async () => {
    storage.set(KEY, 'r1')
    fetchItinerary.mockRejectedValue(new Error('404'))
    vi.spyOn(console, 'warn').mockImplementation(() => undefined)
    const { bridge, store } = await launch()
    await bridge.restoreItineraryOverlay()
    expect(store.displayedItinerary).toBeNull()
  })
})

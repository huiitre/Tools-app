import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import { useNavigationStore } from '@/modules/EliteDangerous/navigation/store/navigation.store'
import type { ItineraryDetail } from '../types/itinerary.types'
import { starRisk, starWords } from '../utils/travelStar'

const updateProgress = vi.fn(async () => undefined)
const deleteItinerary = vi.fn(async () => undefined)
vi.mock('../utils/itineraryClipboard', () => ({ copyText: () => undefined }))
vi.mock('@/services/toast', () => ({ default: { error: () => undefined, success: () => undefined } }))
vi.mock('../fetch/itinerary.fetch', () => ({ updateProgress: () => updateProgress(), deleteItinerary: () => deleteItinerary() }))
vi.stubGlobal('localStorage', { getItem: () => null, setItem: () => undefined, removeItem: () => undefined })

import { useItineraryStore } from './itinerary.store'

const jump = (id64: number, distance: number, neutron: boolean, scoopable: boolean) =>
  ({ id64, name: `S${id64}`, jumps: 1, distance, bodies: [], travel: { neutron, refuel: false, scoopable } })

const travel = (source: string, updatedAt = ''): ItineraryDetail => ({
  id: 't', name: 'Vers S3', source, type: 'travel', routeData: '', createdAt: '', updatedAt, currentSystemIndex: 0, currentBodiesDone: [],
  parsedRouteData: { parameters: {}, result: [jump(1, 0, false, true), jump(2, 80, true, true), jump(3, 400, false, false)] },
})

const arrive = (id64: number, live = true, arrivedAt = '') =>
  useNavigationStore().arriveInSystem({ system: { id64, name: `S${id64}`, x: 0, y: 0, z: 0 }, arrivedAt, live })

beforeEach(() => {
  vi.useFakeTimers()
  setActivePinia(createPinia())
  vi.clearAllMocks()
})

describe('trajet calculé par Tools', () => {
  it('montre les prochaines étoiles et la distance restante', () => {
    const store = useItineraryStore()
    store.displayItinerary(travel('tools'))
    expect(store.displayedTracking?.travel).toMatchObject({ remainingLy: 480, stars: [{ name: 'S2', neutron: true }, { name: 'S3', scoopable: false }] })
    expect(store.displayedTracking?.next?.distance).toBe(80)
    expect(store.displayedTracking?.travel?.stars.map(starRisk)).toEqual(['neutron', 'warn'])
    expect(starWords({ neutron: true, refuel: false, scoopable: true })).toEqual(['Neutrons', 'Écopable'])
    // Neutron plotter importé : Spansh ne dit pas si l'étoile est écopable.
    expect(starRisk({ neutron: false, refuel: false })).toBe('unknown')
  })

  it("s'efface à l'arrivée, pas avant, et sans enregistrer un itinéraire disparu", async () => {
    const store = useItineraryStore()
    arrive(1, false)
    store.trackItinerary(travel('tools'))
    store.displayItinerary(store.trackedItinerary!)
    arrive(2)
    expect(deleteItinerary).not.toHaveBeenCalled()
    arrive(3)
    await vi.runAllTimersAsync()
    expect(deleteItinerary).toHaveBeenCalledTimes(1)
    expect(updateProgress).not.toHaveBeenCalled()
    expect([store.trackedItinerary, store.displayedItinerary]).toEqual([null, null])
  })

  it("s'efface aussi quand l'arrivée a eu lieu Tools fermé", async () => {
    arrive(2, false, '2026-12-26T11:00:00Z')
    arrive(3, false, '2026-12-26T11:05:00Z')
    useItineraryStore().trackItinerary(travel('tools', '2026-12-26T10:00:00Z'))
    await vi.runAllTimersAsync()
    expect(deleteItinerary).toHaveBeenCalledTimes(1)
  })

  it('laisse une route importée dans la liste', async () => {
    const store = useItineraryStore()
    arrive(1, false)
    store.trackItinerary(travel('spansh'))
    arrive(2)
    arrive(3)
    await vi.runAllTimersAsync()
    expect(deleteItinerary).not.toHaveBeenCalled()
    expect(store.trackedItinerary?.currentSystemIndex).toBe(2)
  })
})

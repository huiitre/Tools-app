import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import type { ItineraryDetail } from '../types/itinerary.types'
import { useNavigationStore } from '@/modules/EliteDangerous/navigation/store/navigation.store'

const copied: string[] = []
const saved: Array<[number, number[]]> = []
vi.mock('../utils/itineraryClipboard', () => ({ copyText: (text: string) => { copied.push(text) } }))
vi.mock('@/services/toast', () => ({ default: { error: () => {}, success: () => {} } }))
vi.mock('../fetch/itinerary.fetch', () => ({
  updateProgress: async (_: string, index: number, bodies: number[]) => { saved.push([index, [...bodies]]) },
}))

import { useItineraryStore } from './itinerary.store'

const system = (id64: number, name: string) => ({
  id64, name, jumps: 1,
  bodies: [1, 2].map(n => ({ id64: id64 * 10 + n, name: `${name} ${n}`, subtype: '', distance_to_arrival: 1, estimated_scan_value: 0, estimated_mapping_value: 0 })),
})

// Départ sans planète (ignoré), puis quatre étapes.
function itinerary(stepIndex = 0): ItineraryDetail {
  return {
    id: 'x', name: 'Test', source: 'spansh', type: 'exploration', routeData: '', createdAt: '', updatedAt: '',
    currentSystemIndex: stepIndex, currentBodiesDone: [],
    parsedRouteData: { parameters: {}, result: [{ ...system(99, 'Départ'), bodies: [] }, system(1, 'A'), system(2, 'B'), system(3, 'C'), system(4, 'D')] },
  }
}

// Stockage du poste, simulé.
const storage = new Map<string, string>()
vi.stubGlobal('localStorage', {
  getItem: (key: string) => storage.get(key) ?? null,
  setItem: (key: string, value: string) => { storage.set(key, value) },
  removeItem: (key: string) => { storage.delete(key) },
})

let store: ReturnType<typeof useItineraryStore>
let navigation: ReturnType<typeof useNavigationStore>

const arrive = (id64: number, live = true) =>
  navigation.arriveInSystem({ system: { id64, name: `S${id64}`, x: 0, y: 0, z: 0 }, arrivedAt: '', live })
const shown = () => store.displayedTracking
const names = () => [shown()?.previous, shown()?.current?.name, shown()?.next?.name]
const step = () => store.trackedItinerary?.currentSystemIndex

beforeEach(() => {
  vi.useFakeTimers()
  vi.clearAllTimers()
  setActivePinia(createPinia())
  copied.length = 0
  saved.length = 0
  storage.clear()
  navigation = useNavigationStore()
  store = useItineraryStore()
})

describe("suivi de l'itinéraire avec la position en jeu", () => {
  it('arriver sur une étape copie la suivante sans la terminer', () => {
    arrive(900, false)
    store.trackItinerary(itinerary())
    arrive(1)
    expect(step()).toBe(0)
    expect(copied).toEqual(['B'])
  })

  it("quitter une étape ne la termine pas, arriver sur la suivante si", async () => {
    arrive(900, false)
    store.trackItinerary(itinerary())
    arrive(1)
    store.toggleBody(store.trackedItinerary!, 0, 11, true)
    copied.length = 0
    arrive(500)
    arrive(501)
    expect(step()).toBe(0)
    expect(store.trackedItinerary?.currentBodiesDone).toEqual([11])
    expect(copied).toEqual([])
    arrive(2)
    expect(step()).toBe(1)
    expect(store.trackedItinerary?.currentBodiesDone).toEqual([])
    expect(copied).toEqual(['C'])
    await vi.runAllTimersAsync()
    expect(saved[saved.length - 1]).toEqual([1, []])
  })

  it("revenir d'un détour sur l'étape en cours copie de nouveau la suivante", () => {
    arrive(900, false)
    store.trackItinerary(itinerary())
    arrive(1)
    arrive(500)
    copied.length = 0
    arrive(1)
    expect(step()).toBe(0)
    expect(copied).toEqual(['B'])
  })

  it("traverser une étape plus lointaine ne change rien", () => {
    arrive(900, false)
    store.trackItinerary(itinerary())
    arrive(1)
    copied.length = 0
    arrive(3)
    arrive(4)
    expect(step()).toBe(0)
    expect(copied).toEqual([])
  })

  it('garde les planètes cochées tant que le système n’est pas quitté', () => {
    store.trackItinerary(itinerary())
    arrive(500)
    store.toggleBody(store.trackedItinerary!, 0, 11, true)
    arrive(1)
    expect(store.trackedItinerary?.currentBodiesDone).toEqual([11])
  })

  it("une étape terminée à la main avant de partir n'est pas comptée deux fois", () => {
    store.trackItinerary(itinerary())
    arrive(1)
    store.completeSystem(store.trackedItinerary!, 0)
    expect(step()).toBe(1)
    arrive(500)
    expect(step()).toBe(1)
  })

  it('revenir sur une étape déjà faite ne change rien', () => {
    store.trackItinerary(itinerary(2))
    copied.length = 0
    arrive(1)
    expect(step()).toBe(2)
    expect(copied).toEqual([])
  })

  it('quitter la dernière étape ne la termine pas : elle se coche depuis la page', () => {
    store.trackItinerary(itinerary(3))
    arrive(4)
    arrive(500)
    expect(step()).toBe(3)
    store.completeSystem(store.trackedItinerary!, 3)
    expect(step()).toBe(4)
  })

  it('relancer le jeu sur place ne copie rien', () => {
    store.trackItinerary(itinerary())
    navigation.reset()
    arrive(1)
    expect(step()).toBe(0)
    expect(copied).toEqual([])
  })

  it('ignore les arrivées relues et un itinéraire non suivi', () => {
    const other = itinerary()
    store.currentItinerary = other
    arrive(1)
    arrive(500)
    expect(other.currentSystemIndex).toBe(0)
    store.trackItinerary(other)
    navigation.reset()
    copied.length = 0
    arrive(3, false)
    expect(step()).toBe(0)
    expect(copied).toEqual([])
  })

  it('cocher à la main un système plus loin termine aussi ceux d’avant', async () => {
    const route = itinerary()
    store.checkBody(route, 0, 11, true)
    store.completeSystem(route, 2)
    expect(route.currentSystemIndex).toBe(3)
    expect(route.currentBodiesDone).toEqual([])
    expect(copied).toEqual(['D'])
    // Un système déjà terminé ne fait pas reculer la route.
    store.completeSystem(route, 0)
    expect(route.currentSystemIndex).toBe(3)
    await vi.runAllTimersAsync()
    expect(saved).toEqual([[3, []]])
  })

  it("cocher une étape date la route dans la liste : elle remonte en tête du tri par utilisation", () => {
    vi.setSystemTime('2026-12-23T12:00:00Z')
    const { id, name, source, type, createdAt } = itinerary()
    store.itineraries = [{ id, name, source, type, createdAt, currentSystemIndex: 0, totalSystems: 4, updatedAt: '2026-12-01T00:00:00Z' }]
    store.checkBody(itinerary(), 0, 11, true)
    expect(store.itineraries[0].updatedAt).toBe('2026-12-23T12:00:00.000Z')
  })

  it("la page s'ouvre sur la route de l'overlay, sinon sur la liste", () => {
    store.currentItinerary = itinerary()
    store.openDisplayedItinerary()
    expect(store.currentItinerary).toBeNull()
    store.displayItinerary(itinerary())
    store.openDisplayedItinerary()
    expect(store.currentItinerary?.id).toBe('x')
  })

  it("cocher toutes les planètes dans l'overlay reste sur le système, depuis la page le termine", () => {
    store.trackItinerary(itinerary())
    arrive(1)
    store.checkBody(store.trackedItinerary!, 0, 11, true)
    store.checkBody(store.trackedItinerary!, 0, 12, true)
    expect(step()).toBe(0)
    store.displayItinerary(store.trackedItinerary!)
    expect(shown()?.current?.bodies.map(b => b.done)).toEqual([true, true])
    store.checkBody(store.trackedItinerary!, 0, 12, false)
    expect(store.trackedItinerary?.currentBodiesDone).toEqual([11])
    store.toggleBody(store.trackedItinerary!, 0, 12, true)
    expect(step()).toBe(1)
  })

  it('rattrape les sauts faits sans suivi depuis la dernière sauvegarde', () => {
    const at = (id64: number, arrivedAt: string) =>
      navigation.arriveInSystem({ system: { id64, name: `S${id64}`, x: 0, y: 0, z: 0 }, arrivedAt, live: false })
    at(2, '2026-12-13T09:00:00Z')
    at(1, '2026-12-13T11:00:00Z')
    at(500, '2026-12-13T12:00:00Z')
    store.trackItinerary({ ...itinerary(), updatedAt: '2026-12-13T10:00:00Z' })
    // Le passage en 2, antérieur à la sauvegarde, ne compte pas.
    expect(step()).toBe(0)
    at(2, '2026-12-13T13:00:00Z')
    store.trackItinerary({ ...itinerary(), updatedAt: '2026-12-13T10:00:00Z' })
    expect(step()).toBe(1)
    expect(copied).toEqual([])
  })
})

describe('précédent, étape en cours, suivant', () => {
  const follow = (stepIndex = 0) => {
    const route = itinerary(stepIndex)
    store.trackItinerary(route)
    store.displayItinerary(route)
  }

  it('sur une étape', () => {
    follow()
    arrive(1)
    expect(names()).toEqual([null, 'A', 'B'])
    expect(shown()?.current?.location).toBe('here')
    arrive(2)
    expect(names()).toEqual(['A', 'B', 'C'])
    expect(shown()?.current?.location).toBe('here')
  })

  it("en détour, l'étape en cours reste affichée avec ses planètes", () => {
    follow(1)
    arrive(2)
    store.checkBody(store.trackedItinerary!, 1, 21, true)
    arrive(500)
    expect(names()).toEqual(['A', 'B', 'C'])
    expect(shown()?.current?.location).toBe('elsewhere')
    expect(shown()?.current?.bodies.map(b => b.done)).toEqual([true, false])
  })

  it('position inconnue, dernière étape, puis route terminée', () => {
    follow(3)
    expect(names()).toEqual(['C', 'D', undefined])
    expect(shown()?.current?.location).toBe('unknown')
    store.completeSystem(store.trackedItinerary!, 3)
    expect(shown()?.current).toBeNull()
    expect(shown()?.previous).toBe('D')
  })
})

describe("l'affichage (overlay) et le suivi sont indépendants", () => {
  it("arrêter ou reprendre le suivi garde l'affichage et change seulement le statut", () => {
    const route = itinerary()
    store.trackItinerary(route)
    store.displayItinerary(route)
    expect(shown()?.active).toBe(true)
    store.stopTracking()
    expect(store.isDisplayed('x')).toBe(true)
    expect(shown()?.active).toBe(false)
    store.trackItinerary(store.displayedItinerary!)
    expect(shown()?.active).toBe(true)
  })

  it('afficher ou masquer ne démarre ni n’arrête le suivi', () => {
    store.displayItinerary(itinerary())
    expect(store.trackedItinerary).toBeNull()
    store.trackItinerary(store.displayedItinerary!)
    store.hideItinerary()
    expect(store.isTracked('x')).toBe(true)
  })

  it("rouvrir la route depuis la liste garde l'objet affiché, même suivi arrêté", async () => {
    store.displayItinerary(itinerary())
    await store.loadItinerary('x')
    store.checkBody(store.currentItinerary!, 0, 11, true)
    expect(shown()?.current?.bodies[0].done).toBe(true)
  })

  it("suivi arrêté : arriver sur l'étape suivante n'est pas enregistré, même après la reprise", () => {
    vi.setSystemTime('2026-12-13T12:00:00Z')
    const route = itinerary()
    store.trackItinerary(route)
    store.displayItinerary(route)
    store.stopTracking()
    navigation.arriveInSystem({ system: { id64: 2, name: 'B', x: 0, y: 0, z: 0 }, arrivedAt: '2026-12-13T11:00:00Z', live: true })
    expect(names()).toEqual([null, 'A', 'B'])
    store.trackItinerary(store.displayedItinerary!)
    expect(names()).toEqual([null, 'A', 'B'])
    // Tools relancé sans nouveau saut.
    store.trackItinerary({ ...itinerary(), updatedAt: store.trackedItinerary!.updatedAt })
    expect(step()).toBe(0)
  })
})

describe('arrêt et reprise du suivi', () => {
  const at = (id64: number, arrivedAt: string, live: boolean) =>
    navigation.arriveInSystem({ system: { id64, name: `S${id64}`, x: 0, y: 0, z: 0 }, arrivedAt, live })

  it("suivi arrêté : un détour par un système plus loin n'avance rien et ne copie rien", () => {
    const route = itinerary()
    store.trackItinerary(route)
    arrive(1)
    store.stopTracking()
    copied.length = 0
    arrive(3)
    expect(store.trackedItinerary).toBeNull()
    expect(route.currentSystemIndex).toBe(0)
    expect(copied).toEqual([])
  })

  it("l'arrêt est retenu : rouvrir la route ne relance pas le suivi", () => {
    store.trackItinerary(itinerary())
    store.stopTracking()
    setActivePinia(createPinia())
    store = useItineraryStore()
    store.trackUnlessPaused(itinerary())
    expect(store.trackedItinerary).toBeNull()
    store.trackUnlessPaused({ ...itinerary(), id: 'autre' })
    expect(store.isTracked('autre')).toBe(true)
  })

  it('reprendre ignore les sauts du détour, puis avance au saut suivant', async () => {
    vi.setSystemTime('2026-12-13T12:00:00Z')
    store.trackItinerary({ ...itinerary(1), updatedAt: '2026-12-13T10:00:00Z' })
    store.stopTracking()
    at(4, '2026-12-13T11:00:00Z', true)
    at(500, '2026-12-13T11:30:00Z', true)
    store.trackItinerary({ ...itinerary(1), updatedAt: '2026-12-13T10:00:00Z' })
    expect(step()).toBe(1)
    await vi.runAllTimersAsync()
    expect(saved).toEqual([[1, []]])

    // Tools relancé dans la même partie : le détour reste ignoré.
    const reopened = { ...itinerary(1), updatedAt: store.trackedItinerary!.updatedAt }
    store.trackUnlessPaused(reopened)
    expect(step()).toBe(1)

    at(2, '2026-12-13T12:10:00Z', true)
    expect(step()).toBe(1)
    expect(copied).toEqual(['C'])
    at(3, '2026-12-13T12:20:00Z', true)
    expect(step()).toBe(2)
  })

  it('un trajet garde son départ et repasse par un même système sans sauter d\'étape', () => {
    arrive(900, false)
    const hop = (id64: number, name: string) => ({ id64, name, jumps: 1, distance: 10, bodies: [], travel: { neutron: false, refuel: false } })
    store.trackItinerary({
      ...itinerary(), type: 'travel',
      parsedRouteData: { parameters: {}, result: [hop(1, 'A'), hop(2, 'B'), hop(1, 'A'), hop(3, 'C')] },
    })
    store.displayItinerary(store.trackedItinerary!)
    expect(names()).toEqual([null, 'A', 'B'])
    // Étape plus lointaine : ne valide rien.
    arrive(3)
    expect(step()).toBe(0)
    arrive(2)
    expect(names()).toEqual(['A', 'B', 'A'])
    arrive(1)
    expect(names()).toEqual(['B', 'A', 'C'])
    expect(copied).toEqual(['A', 'C'])
  })
})

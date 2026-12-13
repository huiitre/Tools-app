import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import type { R2rExpeditionDetail } from '../types/r2r.types'
import { useNavigationStore } from '@/modules/EliteDangerous/shared/navigation/navigation.store'

const copied: string[] = []
const saved: Array<[number, number[]]> = []
vi.mock('../utils/r2rClipboard', () => ({ copyText: (text: string) => { copied.push(text) } }))
vi.mock('@/services/toast', () => ({ default: { error: () => {}, success: () => {} } }))
vi.mock('../fetch/r2r.fetch', () => ({
  updateProgress: async (_: string, index: number, bodies: number[]) => { saved.push([index, [...bodies]]) },
}))

import { useR2rStore } from './r2r.store'

const system = (id64: number, name: string) => ({
  id64, name, jumps: 1,
  bodies: [1, 2].map(n => ({ id64: id64 * 10 + n, name: `${name} ${n}`, subtype: '', distance_to_arrival: 1, estimated_scan_value: 0, estimated_mapping_value: 0 })),
})

// Départ sans planète (ignoré), puis quatre étapes.
function expedition(stepIndex = 0): R2rExpeditionDetail {
  return {
    id: 'x', name: 'Test', source: 'spansh', routeData: '', createdAt: '', updatedAt: '',
    currentSystemIndex: stepIndex, currentBodiesDone: [],
    parsedRouteData: { parameters: {}, result: [{ ...system(99, 'Départ'), bodies: [] }, system(1, 'A'), system(2, 'B'), system(3, 'C'), system(4, 'D')] },
  }
}

// Stockage du poste, simulé.
const storage = new Map<string, string>()
vi.stubGlobal('localStorage', {
  getItem: (key: string) => storage.get(key) ?? null,
  setItem: (key: string, value: string) => { storage.set(key, value) },
})

let store: ReturnType<typeof useR2rStore>
let navigation: ReturnType<typeof useNavigationStore>

const arrive = (id64: number, live = true) =>
  navigation.arriveInSystem({ system: { id64, name: `S${id64}`, x: 0, y: 0, z: 0 }, arrivedAt: '', live })
const shown = () => store.displayedTracking
const names = () => [shown()?.previous, shown()?.current?.name, shown()?.next?.name]
const step = () => store.trackedExpedition?.currentSystemIndex

beforeEach(() => {
  vi.useFakeTimers()
  vi.clearAllTimers()
  setActivePinia(createPinia())
  copied.length = 0
  saved.length = 0
  storage.clear()
  navigation = useNavigationStore()
  store = useR2rStore()
})

describe("suivi de l'itinéraire avec la position en jeu", () => {
  it('arriver sur une étape copie la suivante sans la terminer', () => {
    arrive(900, false)
    store.trackExpedition(expedition())
    arrive(1)
    expect(step()).toBe(0)
    expect(copied).toEqual(['B'])
  })

  it("quitter une étape ne la termine pas, arriver sur la suivante si", async () => {
    arrive(900, false)
    store.trackExpedition(expedition())
    arrive(1)
    store.toggleBody(store.trackedExpedition!, 0, 11, true)
    copied.length = 0
    arrive(500)
    arrive(501)
    expect(step()).toBe(0)
    expect(store.trackedExpedition?.currentBodiesDone).toEqual([11])
    expect(copied).toEqual([])
    arrive(2)
    expect(step()).toBe(1)
    expect(store.trackedExpedition?.currentBodiesDone).toEqual([])
    expect(copied).toEqual(['C'])
    await vi.runAllTimersAsync()
    expect(saved[saved.length - 1]).toEqual([1, []])
  })

  it("revenir d'un détour sur l'étape en cours copie de nouveau la suivante", () => {
    arrive(900, false)
    store.trackExpedition(expedition())
    arrive(1)
    arrive(500)
    copied.length = 0
    arrive(1)
    expect(step()).toBe(0)
    expect(copied).toEqual(['B'])
  })

  it("traverser une étape plus lointaine ne change rien", () => {
    arrive(900, false)
    store.trackExpedition(expedition())
    arrive(1)
    copied.length = 0
    arrive(3)
    arrive(4)
    expect(step()).toBe(0)
    expect(copied).toEqual([])
  })

  it('garde les planètes cochées tant que le système n’est pas quitté', () => {
    store.trackExpedition(expedition())
    arrive(500)
    store.toggleBody(store.trackedExpedition!, 0, 11, true)
    arrive(1)
    expect(store.trackedExpedition?.currentBodiesDone).toEqual([11])
  })

  it("une étape terminée à la main avant de partir n'est pas comptée deux fois", () => {
    store.trackExpedition(expedition())
    arrive(1)
    store.completeSystem(store.trackedExpedition!, 0)
    expect(step()).toBe(1)
    arrive(500)
    expect(step()).toBe(1)
  })

  it('revenir sur une étape déjà faite ne change rien', () => {
    store.trackExpedition(expedition(2))
    copied.length = 0
    arrive(1)
    expect(step()).toBe(2)
    expect(copied).toEqual([])
  })

  it('quitter la dernière étape ne la termine pas : elle se coche depuis la page', () => {
    store.trackExpedition(expedition(3))
    arrive(4)
    arrive(500)
    expect(step()).toBe(3)
    store.completeSystem(store.trackedExpedition!, 3)
    expect(step()).toBe(4)
  })

  it('relancer le jeu sur place ne copie rien', () => {
    store.trackExpedition(expedition())
    navigation.reset()
    arrive(1)
    expect(step()).toBe(0)
    expect(copied).toEqual([])
  })

  it('ignore les arrivées relues et une expédition non suivie', () => {
    const other = expedition()
    store.currentExpedition = other
    arrive(1)
    arrive(500)
    expect(other.currentSystemIndex).toBe(0)
    store.trackExpedition(other)
    navigation.reset()
    copied.length = 0
    arrive(3, false)
    expect(step()).toBe(0)
    expect(copied).toEqual([])
  })

  it("cocher toutes les planètes dans l'overlay reste sur le système, depuis la page le termine", () => {
    store.trackExpedition(expedition())
    arrive(1)
    store.checkBody(store.trackedExpedition!, 0, 11, true)
    store.checkBody(store.trackedExpedition!, 0, 12, true)
    expect(step()).toBe(0)
    store.displayExpedition(store.trackedExpedition!)
    expect(shown()?.current?.bodies.map(b => b.done)).toEqual([true, true])
    store.checkBody(store.trackedExpedition!, 0, 12, false)
    expect(store.trackedExpedition?.currentBodiesDone).toEqual([11])
    store.toggleBody(store.trackedExpedition!, 0, 12, true)
    expect(step()).toBe(1)
  })

  it('rattrape les sauts faits sans suivi depuis la dernière sauvegarde', () => {
    const at = (id64: number, arrivedAt: string) =>
      navigation.arriveInSystem({ system: { id64, name: `S${id64}`, x: 0, y: 0, z: 0 }, arrivedAt, live: false })
    at(2, '2026-12-13T09:00:00Z')
    at(1, '2026-12-13T11:00:00Z')
    at(500, '2026-12-13T12:00:00Z')
    store.trackExpedition({ ...expedition(), updatedAt: '2026-12-13T10:00:00Z' })
    // Le passage en 2, antérieur à la sauvegarde, ne compte pas.
    expect(step()).toBe(0)
    at(2, '2026-12-13T13:00:00Z')
    store.trackExpedition({ ...expedition(), updatedAt: '2026-12-13T10:00:00Z' })
    expect(step()).toBe(1)
    expect(copied).toEqual([])
  })
})

describe('précédent, étape en cours, suivant', () => {
  const follow = (stepIndex = 0) => {
    const route = expedition(stepIndex)
    store.trackExpedition(route)
    store.displayExpedition(route)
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
    store.checkBody(store.trackedExpedition!, 1, 21, true)
    arrive(500)
    expect(names()).toEqual(['A', 'B', 'C'])
    expect(shown()?.current?.location).toBe('elsewhere')
    expect(shown()?.current?.bodies.map(b => b.done)).toEqual([true, false])
  })

  it('position inconnue, dernière étape, puis route terminée', () => {
    follow(3)
    expect(names()).toEqual(['C', 'D', undefined])
    expect(shown()?.current?.location).toBe('unknown')
    store.completeSystem(store.trackedExpedition!, 3)
    expect(shown()?.current).toBeNull()
    expect(shown()?.previous).toBe('D')
  })
})

describe("l'affichage (overlay) et le suivi sont indépendants", () => {
  it("arrêter ou reprendre le suivi garde l'affichage et change seulement le statut", () => {
    const route = expedition()
    store.trackExpedition(route)
    store.displayExpedition(route)
    expect(shown()?.active).toBe(true)
    store.stopTracking()
    expect(store.isDisplayed('x')).toBe(true)
    expect(shown()?.active).toBe(false)
    store.trackExpedition(store.displayedExpedition!)
    expect(shown()?.active).toBe(true)
  })

  it('afficher ou masquer ne démarre ni n’arrête le suivi', () => {
    store.displayExpedition(expedition())
    expect(store.trackedExpedition).toBeNull()
    store.trackExpedition(store.displayedExpedition!)
    store.hideExpedition()
    expect(store.isTracked('x')).toBe(true)
  })

  it("rouvrir la route depuis la liste garde l'objet affiché, même suivi arrêté", async () => {
    store.displayExpedition(expedition())
    await store.loadExpedition('x')
    store.checkBody(store.currentExpedition!, 0, 11, true)
    expect(shown()?.current?.bodies[0].done).toBe(true)
  })

  it("suivi arrêté : arriver sur l'étape suivante n'est pas enregistré, même après la reprise", () => {
    vi.setSystemTime('2026-12-13T12:00:00Z')
    const route = expedition()
    store.trackExpedition(route)
    store.displayExpedition(route)
    store.stopTracking()
    navigation.arriveInSystem({ system: { id64: 2, name: 'B', x: 0, y: 0, z: 0 }, arrivedAt: '2026-12-13T11:00:00Z', live: true })
    expect(names()).toEqual([null, 'A', 'B'])
    store.trackExpedition(store.displayedExpedition!)
    expect(names()).toEqual([null, 'A', 'B'])
    // Tools relancé sans nouveau saut.
    store.trackExpedition({ ...expedition(), updatedAt: store.trackedExpedition!.updatedAt })
    expect(step()).toBe(0)
  })
})

describe('arrêt et reprise du suivi', () => {
  const at = (id64: number, arrivedAt: string, live: boolean) =>
    navigation.arriveInSystem({ system: { id64, name: `S${id64}`, x: 0, y: 0, z: 0 }, arrivedAt, live })

  it("suivi arrêté : un détour par un système plus loin n'avance rien et ne copie rien", () => {
    const route = expedition()
    store.trackExpedition(route)
    arrive(1)
    store.stopTracking()
    copied.length = 0
    arrive(3)
    expect(store.trackedExpedition).toBeNull()
    expect(route.currentSystemIndex).toBe(0)
    expect(copied).toEqual([])
  })

  it("l'arrêt est retenu : rouvrir la route ne relance pas le suivi", () => {
    store.trackExpedition(expedition())
    store.stopTracking()
    setActivePinia(createPinia())
    store = useR2rStore()
    store.trackUnlessPaused(expedition())
    expect(store.trackedExpedition).toBeNull()
    store.trackUnlessPaused({ ...expedition(), id: 'autre' })
    expect(store.isTracked('autre')).toBe(true)
  })

  it('reprendre ignore les sauts du détour, puis avance au saut suivant', async () => {
    vi.setSystemTime('2026-12-13T12:00:00Z')
    store.trackExpedition({ ...expedition(1), updatedAt: '2026-12-13T10:00:00Z' })
    store.stopTracking()
    at(4, '2026-12-13T11:00:00Z', true)
    at(500, '2026-12-13T11:30:00Z', true)
    store.trackExpedition({ ...expedition(1), updatedAt: '2026-12-13T10:00:00Z' })
    expect(step()).toBe(1)
    await vi.runAllTimersAsync()
    expect(saved).toEqual([[1, []]])

    // Tools relancé dans la même partie : le détour reste ignoré.
    const reopened = { ...expedition(1), updatedAt: store.trackedExpedition!.updatedAt }
    store.trackUnlessPaused(reopened)
    expect(step()).toBe(1)

    at(2, '2026-12-13T12:10:00Z', true)
    expect(step()).toBe(1)
    expect(copied).toEqual(['C'])
    at(3, '2026-12-13T12:20:00Z', true)
    expect(step()).toBe(2)
  })
})

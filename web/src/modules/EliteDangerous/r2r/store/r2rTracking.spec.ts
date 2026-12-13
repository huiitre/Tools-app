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
const names = () => [store.tracking?.previous, store.tracking?.current?.name, store.tracking?.next?.name]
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

  it('quitter une étape la termine, les sauts intermédiaires ne changent plus rien', async () => {
    arrive(900, false)
    store.trackExpedition(expedition())
    arrive(1)
    store.toggleBody(store.trackedExpedition!, 0, 11, true)
    copied.length = 0
    arrive(500)
    arrive(501)
    expect(step()).toBe(1)
    expect(store.trackedExpedition?.currentBodiesDone).toEqual([])
    expect(copied).toEqual([])
    arrive(2)
    expect(step()).toBe(1)
    expect(copied).toEqual(['C'])
    await vi.runAllTimersAsync()
    expect(saved[saved.length - 1]).toEqual([1, []])
  })

  it("sauter directement d'une étape à la suivante, ou plus loin", () => {
    arrive(900, false)
    store.trackExpedition(expedition())
    arrive(1)
    arrive(2)
    expect(step()).toBe(1)
    arrive(4)
    expect(step()).toBe(3)
    expect(copied).toEqual(['B', 'C'])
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

  it('quitter la dernière étape termine la route', () => {
    store.trackExpedition(expedition(3))
    arrive(4)
    arrive(500)
    expect(step()).toBe(4)
    expect(store.tracking?.next).toBeNull()
  })

  it('démarrer le suivi sur une étape la prend en compte, sans rien copier', () => {
    arrive(2, false)
    store.trackExpedition(expedition())
    expect(step()).toBe(1)
    expect(copied).toEqual([])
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
    expect(store.tracking?.current?.bodies.map(b => b.done)).toEqual([true, true])
    store.checkBody(store.trackedExpedition!, 0, 12, false)
    expect(store.trackedExpedition?.currentBodiesDone).toEqual([11])
    store.toggleBody(store.trackedExpedition!, 0, 12, true)
    expect(step()).toBe(1)
  })

  it('rattrape les sauts faits sans suivi depuis la dernière sauvegarde', () => {
    const at = (id64: number, arrivedAt: string) =>
      navigation.arriveInSystem({ system: { id64, name: `S${id64}`, x: 0, y: 0, z: 0 }, arrivedAt, live: false })
    at(3, '2026-12-13T09:00:00Z')
    at(1, '2026-12-13T11:00:00Z')
    at(500, '2026-12-13T12:00:00Z')
    store.trackExpedition({ ...expedition(), updatedAt: '2026-12-13T10:00:00Z' })
    // Le passage en 3, antérieur à la sauvegarde, ne compte pas ; l'étape 1 a été quittée.
    expect(step()).toBe(1)
    expect(copied).toEqual([])
  })
})

describe('précédent, actuel, suivant', () => {
  it('sur une étape', () => {
    store.trackExpedition(expedition())
    arrive(1)
    expect(names()).toEqual([null, 'A', 'B'])
    arrive(2)
    expect(names()).toEqual(['A', 'B', 'C'])
    expect(store.tracking?.current?.editable).toBe(true)
    expect(store.tracking?.next?.jumps).toBe(1)
  })

  it('entre deux étapes', () => {
    store.trackExpedition(expedition())
    arrive(1)
    arrive(500)
    expect(names()).toEqual(['A', 'S500', 'B'])
    expect(store.tracking?.current).toMatchObject({ onRoute: false, bodies: [] })
    expect(store.tracking?.next?.jumps).toBeNull()
  })

  it('système terminé depuis la page alors que le commandant y est encore', () => {
    store.trackExpedition(expedition(1))
    arrive(2)
    store.completeSystem(store.trackedExpedition!, 1)
    expect(names()).toEqual(['A', 'B', 'C'])
    expect(store.tracking?.current?.editable).toBe(false)
    expect(store.tracking?.current?.bodies.every(b => b.done)).toBe(true)
  })

  it('retour volontaire sur une étape déjà faite', () => {
    store.trackExpedition(expedition(3))
    arrive(1)
    expect(names()).toEqual(['C', 'A', 'D'])
  })

  it('position inconnue, puis fin de route', () => {
    store.trackExpedition(expedition(3))
    expect(names()).toEqual(['C', undefined, 'D'])
    arrive(4)
    expect(names()).toEqual(['C', 'D', undefined])
    arrive(500)
    expect(names()).toEqual(['D', 'S500', undefined])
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

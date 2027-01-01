import { createPinia, setActivePinia } from 'pinia'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { useNavigationStore } from '@/modules/EliteDangerous/navigation/store/navigation.store'
import { fetchFootfall } from '@/modules/EliteDangerous/system/fetch/galaxy.fetch'
import * as searchFetch from '../fetch/search.fetch'
import type { FoundBody } from '../types/search.types'
import { useBodySearchStore } from './bodySearch.store'
import { useVisitsStore } from './visits.store'

vi.mock('../fetch/search.fetch')
vi.mock('@/modules/EliteDangerous/system/fetch/galaxy.fetch')

const body = (bodyId: number) => ({ bodyId, name: `Astre ${bodyId}` }) as FoundBody
const systems = [
  { id64: 1, name: 'Vu', distance: 1, bodies: [body(1)] },
  { id64: 2, name: 'Neuf', distance: 2, bodies: [1, 2, 3, 4, 5, 6, 7].map(body) },
]

describe('recherche de corps célestes', () => {
  beforeEach(() => {
    vi.stubGlobal('localStorage', { getItem: () => null, setItem: () => undefined })
    setActivePinia(createPinia())
    vi.mocked(searchFetch.searchBodies).mockReset().mockResolvedValue({ data: { total: 8, bodyCount: 8, systems } } as never)
    vi.mocked(fetchFootfall).mockReset()
    useNavigationStore().arriveInSystem({ system: { id64: 9, name: 'Ici', x: 1, y: 2, z: 3 }, arrivedAt: 't', live: true })
    useVisitsStore().recordArrival(1)
  })

  it('part de la position du commandant et décoche les systèmes déjà visités', async () => {
    const store = useBodySearchStore()
    await store.run()
    expect(searchFetch.searchBodies).toHaveBeenCalledWith(expect.objectContaining({ origin: 'Ici' }), { x: 1, y: 2, z: 3 })
    expect(store.chosenSystems.map(system => system.name)).toEqual(['Neuf'])

    store.chooseSystem(systems[0], true)
    expect(store.chosenSystems).toHaveLength(2)
  })

  it('remplit le départ à l\'ouverture, sans suivre les sauts ni écraser une saisie', async () => {
    const store = useBodySearchStore()
    const jumpTo = (name: string) => useNavigationStore().arriveInSystem({ system: { id64: name.length, name, x: 7, y: 8, z: 9 }, arrivedAt: 't', live: true })
    store.prefillOrigin()
    expect(store.criteria.origin).toBe('Ici')

    jumpTo('Suivant')
    expect(store.criteria.origin).toBe('Ici')
    await store.run()
    expect(searchFetch.searchBodies).toHaveBeenLastCalledWith(expect.objectContaining({ origin: 'Ici' }), { x: 1, y: 2, z: 3 })

    store.prefillOrigin()
    expect(store.criteria.origin).toBe('Suivant')

    store.criteria.origin = 'Sol'
    store.prefillOrigin()
    expect(store.criteria.origin).toBe('Sol')
  })

  it('sans position connue, le départ reste vide', () => {
    useNavigationStore().reset()
    const store = useBodySearchStore()
    store.prefillOrigin()
    expect(store.criteria.origin).toBeNull()
  })

  it('garde le départ de la dernière visite sans position connue, et le remplace sinon', async () => {
    const lastTime = JSON.stringify({ origin: 'Sol', radius: 50 })
    vi.stubGlobal('localStorage', { getItem: () => lastTime, setItem: () => undefined })
    vi.mocked(searchFetch.saveSearch).mockResolvedValue({ data: { id: 1 } } as never)
    vi.mocked(searchFetch.fetchSearches).mockResolvedValue({ data: [] } as never)
    useNavigationStore().reset()
    const store = useBodySearchStore()
    store.prefillOrigin()
    await store.saveAs('Essai', false)
    expect(searchFetch.saveSearch).toHaveBeenLastCalledWith('BODIES', 'Essai', expect.objectContaining({ origin: 'Sol' }))

    useNavigationStore().arriveInSystem({ system: { id64: 9, name: 'Ici', x: 1, y: 2, z: 3 }, arrivedAt: 't', live: true })
    store.prefillOrigin()
    expect(store.criteria.origin).toBe('Ici')
  })

  it("n'enregistre pas un départ rempli par la page", async () => {
    vi.mocked(searchFetch.saveSearch).mockResolvedValue({ data: { id: 1 } } as never)
    vi.mocked(searchFetch.fetchSearches).mockResolvedValue({ data: [] } as never)
    const store = useBodySearchStore()
    store.prefillOrigin()
    await store.saveAs('Essai', false)
    expect(searchFetch.saveSearch).toHaveBeenLastCalledWith('BODIES', 'Essai', expect.objectContaining({ origin: null }))
    store.criteria.origin = 'Sol'
    await store.saveAs('Essai', false)
    expect(searchFetch.saveSearch).toHaveBeenLastCalledWith('BODIES', 'Essai', expect.objectContaining({ origin: 'Sol' }))
  })

  it("un autre départ part sans la position du commandant", async () => {
    const store = useBodySearchStore()
    store.criteria.origin = 'Sol'
    await store.run()
    expect(searchFetch.searchBodies).toHaveBeenCalledWith(expect.objectContaining({ origin: 'Sol' }), null)
  })

  it('vérifie par six et décoche les planètes déjà foulées', async () => {
    vi.mocked(fetchFootfall).mockImplementation(async (_, ids) => ids.map(bodyId => ({ bodyId, wasFootfalled: bodyId === 7, seenAt: null })))
    const store = useBodySearchStore()
    await store.run()
    expect(await store.checkFootfalls()).toBe(1)
    expect(vi.mocked(fetchFootfall).mock.calls.map(call => call[1].length)).toEqual([6, 1])
    expect(store.chosenSystems[0].bodies.map(item => item.bodyId)).toEqual([1, 2, 3, 4, 5, 6])
    expect(store.footfallProgress).toBeNull()
  })

  it("s'arrête quand la source ne répond plus", async () => {
    vi.mocked(fetchFootfall).mockResolvedValue([])
    const store = useBodySearchStore()
    await store.run()
    expect(await store.checkFootfalls()).toBeNull()
    expect(fetchFootfall).toHaveBeenCalledTimes(1)
  })
})

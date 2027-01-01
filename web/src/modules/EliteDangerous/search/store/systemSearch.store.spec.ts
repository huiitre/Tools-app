import { createPinia, setActivePinia } from 'pinia'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { useNavigationStore } from '@/modules/EliteDangerous/navigation/store/navigation.store'
import * as searchFetch from '../fetch/search.fetch'
import { emptySystemCriteria } from '../utils/systemSearchCriteria'
import { useSystemSearchStore } from './systemSearch.store'
import { useVisitsStore } from './visits.store'

vi.mock('../fetch/search.fetch')

const systems = [{ id64: 1, name: 'Vu', distance: 1 }, { id64: 2, name: 'Neuf', distance: 2 }]
const war = { id: 5, code: 'guerre', name: 'Guerre', type: 'SYSTEMS', criteria: { ...emptySystemCriteria(), factionStates: ['War'] } }

describe('recherche de systèmes', () => {
  beforeEach(() => {
    vi.stubGlobal('localStorage', { getItem: () => null, setItem: () => undefined })
    setActivePinia(createPinia())
    vi.mocked(searchFetch.searchSystems).mockReset().mockResolvedValue({ data: { total: 2, systems } } as never)
    vi.mocked(searchFetch.fetchSearches).mockReset().mockResolvedValue({ data: [war] } as never)
    useNavigationStore().arriveInSystem({ system: { id64: 9, name: 'Ici', x: 1, y: 2, z: 3 }, arrivedAt: 't', live: true })
    useVisitsStore().recordArrival(1)
  })

  it('part de la position du commandant et garde les systèmes déjà visités', async () => {
    const store = useSystemSearchStore()
    await store.run()
    expect(searchFetch.searchSystems).toHaveBeenCalledWith(expect.objectContaining({ origin: 'Ici' }), { x: 1, y: 2, z: 3 })
    expect(store.result?.systems).toHaveLength(2)
    expect(store.chosenSystems).toEqual([])
  })

  it('une recherche enregistrée se relance depuis la position du moment', async () => {
    const store = useSystemSearchStore()
    store.prefillOrigin()
    await store.loadSearches()
    expect(searchFetch.fetchSearches).toHaveBeenCalledWith('SYSTEMS')
    store.applySearch(store.searches[0])
    await store.run()
    expect(searchFetch.searchSystems).toHaveBeenCalledWith(expect.objectContaining({ origin: 'Ici', factionStates: ['War'] }), expect.anything())
    expect(store.activeSearchChanged).toBe(false)
    store.criteria.radius = 50
    expect(store.activeSearchChanged).toBe(true)
  })

  it("s'enregistre comme recherche système, sans la position du commandant", async () => {
    vi.mocked(searchFetch.saveSystemSearch).mockResolvedValue({ data: { id: 5 } } as never)
    const store = useSystemSearchStore()
    store.prefillOrigin()
    await store.saveAs('Guerre', true)
    expect(searchFetch.saveSystemSearch).toHaveBeenCalledWith('SYSTEMS', 'Guerre', expect.objectContaining({ origin: null }))
  })

  it('crée un itinéraire avec les systèmes cochés, sans astre', async () => {
    vi.mocked(searchFetch.createBodyItinerary).mockResolvedValue({ data: { id: 'r', source: 'Ici' } } as never)
    const store = useSystemSearchStore()
    await store.run()
    store.chooseSystem(store.result!.systems[1], true)
    await store.createItinerary('Essai', 60)
    expect(searchFetch.createBodyItinerary).toHaveBeenCalledWith(expect.objectContaining({ systems: [{ id64: 2, name: 'Neuf', distance: 2, bodies: [] }] }))
  })
})

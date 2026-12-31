import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import type { PowerplaySystem } from '../types/powerplay.types'

const { hub } = vi.hoisted(() => ({ hub: { on: vi.fn(), off: vi.fn(), followTopic: vi.fn(), unfollowTopic: vi.fn() } }))
vi.stubGlobal('localStorage', { getItem: () => null, setItem: () => undefined })
vi.mock('@/modules/Core/Realtime/infrastructure/coreHubConnection', () => ({ coreHubConnection: hub }))
vi.mock('@/modules/EliteDangerous/eddn/fetch/eddn.fetch')
vi.mock('../fetch/powerplay.fetch')

import { useNavigationStore } from '@/modules/EliteDangerous/navigation/store/navigation.store'
import { fetchCheapGoodsBuyers, fetchPowerplaySystems, fetchRareGoods, fetchServiceStations } from '../fetch/powerplay.fetch'
import { originRefusal } from '../utils/powerplayLabels'
import { usePledgeStore } from './pledge.store'
import { usePowerplaySearchStore } from './powerplaySearch.store'
import { usePowerplaySystemsStore } from './powerplaySystems.store'

const system = (systemAddress: number, observedAt: string, undermining = 0): PowerplaySystem => ({
  systemAddress, name: `S${systemAddress}`, x: 3, y: 4, z: 0, state: 'Exploited', controllingPower: 'Yuri Grom', powers: ['Yuri Grom'],
  controlProgress: 0.1, reinforcement: 0, undermining, conflictProgress: {}, anarchy: false, observedAt,
})
const answer = (...systems: PowerplaySystem[]) => ({ data: { origin: { x: 0, y: 0, z: 0 }, originCheck: { systemName: null, verdict: 'NoService', stationName: null }, systems } }) as never

beforeEach(() => {
  vi.clearAllMocks()
  vi.mocked(fetchServiceStations).mockResolvedValue({ data: [] } as never)
  setActivePinia(createPinia())
  usePledgeStore().setPower('A. Lavigny-Duval')
  useNavigationStore().arriveInSystem({ system: { id64: 9, name: 'Ici', x: 1, y: 2, z: 3 }, arrivedAt: '', live: false })
})

describe('recherche Powerplay', () => {
  it('part de la Puissance et de la position en jeu, sauf choix contraire', async () => {
    vi.mocked(fetchPowerplaySystems).mockResolvedValue(answer(system(1, 'a')))
    const store = usePowerplaySearchStore()
    await store.search()
    expect(fetchPowerplaySystems).toHaveBeenLastCalledWith(expect.objectContaining({ power: 'A. Lavigny-Duval', position: { x: 1, y: 2, z: 3 } }))
    expect(store.found[0].distance).toBe(5)

    store.power = 'Yuri Grom'
    store.origin = ' Sol '
    await store.search()
    expect(fetchPowerplaySystems).toHaveBeenLastCalledWith(expect.objectContaining({ power: 'Yuri Grom', origin: 'Sol', position: null }))
  })

  it('suit les objectifs de la tâche et cherche ses stations', async () => {
    vi.mocked(fetchPowerplaySystems).mockResolvedValue(answer(system(1, 'a'), system(2, 'a')))
    vi.mocked(fetchCheapGoodsBuyers).mockResolvedValue({ data: [{ systemAddress: 1 }] } as never)
    vi.mocked(fetchRareGoods).mockResolvedValue({ data: [] } as never)
    const store = usePowerplaySearchStore()

    store.chooseTask('CHEAP_GOODS')
    expect(store.choice.objective).toBe('UNDERMINING')
    await store.search()
    expect(fetchCheapGoodsBuyers).toHaveBeenCalledWith([1, 2])
    expect(store.offers).toHaveLength(1)

    // La sape reste possible pour cette tâche : l'objectif choisi est gardé.
    store.chooseTask('RARE_GOODS')
    expect(store.choice.objective).toBe('UNDERMINING')
    await store.search()
    expect(fetchRareGoods).toHaveBeenCalledWith({ x: 0, y: 0, z: 0 })

    store.chooseTask(null)
    await store.search()
    expect(store.offers).toBeNull()
  })

  it('passe par le contact de la Puissance avant ou après la tâche', async () => {
    vi.mocked(fetchPowerplaySystems).mockImplementation(async request => answer(system(request.service === 'PowerContact' && request.origin === '' && request.objective === 'REINFORCEMENT' ? 7 : 1, 'a')))
    vi.mocked(fetchServiceStations).mockImplementation(async systems => ({ data: systems.map(systemAddress => ({ marketId: systemAddress, systemAddress })) }) as never)
    const store = usePowerplaySearchStore()

    store.chooseTask('POWER_GOODS')
    store.choice.objective = 'ACQUISITION'
    await store.search()
    expect(fetchPowerplaySystems).toHaveBeenLastCalledWith(expect.objectContaining({ objective: 'REINFORCEMENT', states: ['Fortified', 'Stronghold'], service: 'PowerContact' }))
    expect(store.searchedContact?.when).toBe('BEFORE')
    expect(store.contacts?.map(item => item.system.systemAddress)).toEqual([7])
    expect([...store.places.keys()]).toEqual([1, 7])

    // En renforcement, les données se rendent sur place.
    store.chooseTask('POWER_DATA')
    store.choice.objective = 'REINFORCEMENT'
    await store.search()
    expect(store.contacts).toBeNull()

    store.chooseTask('BOUNTIES')
    await store.search()
    expect(fetchPowerplaySystems).toHaveBeenLastCalledWith(expect.objectContaining({ avoidAnarchy: true, service: null }))

    store.chooseTask('SHIP_SCANS')
    await store.search()
    expect(fetchServiceStations).toHaveBeenLastCalledWith([1], 'Market', true)
  })

  it('un système imposé donne lui-même l\'objectif', async () => {
    vi.mocked(fetchPowerplaySystems).mockResolvedValue(answer(system(1, 'a')))
    const store = usePowerplaySearchStore()
    store.chooseTask('POWER_DATA')
    store.choice.objective = 'REINFORCEMENT'
    store.imposed = ' Bunuson '
    store.origin = 'Ici'
    await store.search()
    // Le système actuel tapé en toutes lettres part de sa position.
    expect(vi.mocked(fetchPowerplaySystems).mock.calls[0][0]).toMatchObject({ system: 'Bunuson', position: { x: 1, y: 2, z: 3 } })
    // Chez une autre Puissance : sape, donc données à rendre ailleurs.
    expect(store.searchedContact?.when).toBe('AFTER')
  })

  it('dit si le départ convient', async () => {
    vi.mocked(fetchPowerplaySystems).mockResolvedValue(answer(system(1, 'a')))
    const store = usePowerplaySearchStore()
    store.chooseTask('SALVAGE')
    await store.search()
    expect(store.originName).toBe('Ici')
    expect(originRefusal(store.originCheck!, store.searchedService)).toBe('aucune station connue n\'y a «\u00a0Recherche et sauvetage\u00a0»')
  })

  it('ne garde que la dernière recherche lancée', async () => {
    let answerFirst: (value: never) => void = () => undefined
    vi.mocked(fetchPowerplaySystems)
      .mockReturnValueOnce(new Promise(resolve => { answerFirst = resolve }))
      .mockResolvedValueOnce(answer(system(2, 'a')))
    const store = usePowerplaySearchStore()
    const first = store.search()
    await store.search()
    answerFirst(answer(system(1, 'a')))
    await first
    expect(store.found.map(item => item.system.name)).toEqual(['S2'])
  })

  it('met à jour en direct les systèmes chargés, sans revenir en arrière', async () => {
    vi.mocked(fetchPowerplaySystems).mockResolvedValue(answer(system(1, '2026-12-31T10:00:00Z')))
    const store = usePowerplaySearchStore()
    await store.search()
    const shared = usePowerplaySystemsStore()
    shared.follow()
    const receive = hub.on.mock.calls[0][1]

    receive([system(1, '2026-12-31T10:05:00Z', 50), system(2, '2026-12-31T10:05:00Z')])
    receive([system(1, '2026-12-31T09:00:00Z', 10)])
    expect(store.found.map(item => item.system.undermining)).toEqual([50])
    expect(shared.systems.size).toBe(1)

    shared.unfollow()
    expect(hub.unfollowTopic).toHaveBeenCalledWith('elite.powerplay')
  })
})

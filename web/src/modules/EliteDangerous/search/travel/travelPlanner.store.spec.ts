import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import { useCommanderStore } from '@/modules/EliteDangerous/commander/store/commander.store'
import { useNavigationStore } from '@/modules/EliteDangerous/navigation/store/navigation.store'
import { useShipStore } from '@/modules/EliteDangerous/ship/store/ship.store'
import * as searchFetch from '../fetch/search.fetch'
import { useTravelPlannerStore } from './travelPlanner.store'

vi.mock('../fetch/search.fetch')

const summary = { source: 'Ici', destination: 'Colonia', jumps: 20, neutrons: 19, refuels: 2, distanceLy: 9000 }

beforeEach(() => {
  vi.useFakeTimers()
  vi.stubGlobal('localStorage', { getItem: () => null, setItem: () => undefined })
  setActivePinia(createPinia())
  vi.clearAllMocks()
  vi.mocked(searchFetch.startTravelPlan).mockResolvedValue({ data: { jobId: 'j1' } } as never)
  vi.mocked(searchFetch.createTravelItinerary).mockResolvedValue({ data: { id: 'r1', source: 'Ici' } } as never)
})

function pilot() {
  useCommanderStore().commander = { fid: 'F1' } as never
  useShipStore().setInfo({ id: 13, type: 'Caspian', name: null, ident: null, rebuy: 0, maxJumpRangeLy: 93 })
  useShipStore().setCargo({ items: [{ symbol: 'drones', count: 4 }], at: 't' })
  useNavigationStore().arriveInSystem({ system: { id64: 1, name: 'Ici', x: 0, y: 0, z: 0 }, arrivedAt: '', live: false })
}

describe('calcul d’un trajet', () => {
  it('part de la position avec le vaisseau piloté, attend le résultat, puis crée l’itinéraire', async () => {
    pilot()
    const planner = useTravelPlannerStore()
    planner.arrival = ' Colonia '
    vi.mocked(searchFetch.fetchTravelPlan)
      .mockResolvedValueOnce({ data: { finished: false, travel: null } } as never)
      .mockResolvedValue({ data: { finished: true, travel: summary } } as never)

    const running = planner.plan()
    expect(planner.planning).toBe(true)
    await vi.runAllTimersAsync()
    await running

    expect(searchFetch.startTravelPlan).toHaveBeenCalledWith({
      commanderFid: 'F1', shipId: 13, source: 'Ici', destination: 'Colonia', useNeutrons: true, refuelEverywhere: true, cargo: 4,
    })
    expect(searchFetch.fetchTravelPlan).toHaveBeenCalledTimes(2)
    expect(planner.planned).toEqual(summary)
    expect((await planner.createItinerary()).id).toBe('r1')
    expect(searchFetch.createTravelItinerary).toHaveBeenCalledWith('j1')
  })

  it('abandonne un calcul sans fin et le dit', async () => {
    pilot()
    const planner = useTravelPlannerStore()
    planner.arrival = 'Colonia'
    vi.mocked(searchFetch.fetchTravelPlan).mockResolvedValue({ data: { finished: false, travel: null } } as never)
    const refused = expect(planner.plan()).rejects.toThrow('3 minutes')
    await vi.runAllTimersAsync()
    await refused
    expect(planner.planning).toBe(false)
  })

  it('demande le vaisseau et l’arrivée avant de calculer', async () => {
    await expect(useTravelPlannerStore().plan()).rejects.toThrow('Vaisseau inconnu')
    pilot()
    await expect(useTravelPlannerStore().plan()).rejects.toThrow("système d'arrivée")
    expect(searchFetch.startTravelPlan).not.toHaveBeenCalled()
  })
})

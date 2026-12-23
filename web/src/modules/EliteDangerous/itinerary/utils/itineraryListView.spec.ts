import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { ItinerarySummary, ItineraryType } from '../types/itinerary.types'
import { readItinerarySort, saveItinerarySort, visibleItineraries } from './itineraryListView'

const storage = new Map<string, string>()
vi.stubGlobal('localStorage', {
  getItem: (key: string) => storage.get(key) ?? null,
  setItem: (key: string, value: string) => { storage.set(key, value) },
})

const route = (name: string, type: ItineraryType, createdAt: string, updatedAt: string): ItinerarySummary =>
  ({ id: name, name, source: 'spansh', type, currentSystemIndex: 0, totalSystems: 1, createdAt, updatedAt })

const routes = [
  route('Boucle 10', 'trade', '2026-12-01T00:00:00Z', '2026-12-20T00:00:00Z'),
  route('boucle 2', 'trade', '2026-12-03T00:00:00Z', '2026-12-10T00:00:00Z'),
  route('Atlas', 'exobiology', '2026-12-02T00:00:00Z', '2026-12-22T00:00:00Z'),
]
const names = (list: ItinerarySummary[]) => list.map(r => r.name)

beforeEach(() => storage.clear())

describe('liste des itinéraires', () => {
  it('par défaut, la dernière route utilisée en premier', () => {
    expect(names(visibleItineraries(routes, [], readItinerarySort()))).toEqual(['Atlas', 'Boucle 10', 'boucle 2'])
  })

  it('filtre par un ou plusieurs types', () => {
    expect(names(visibleItineraries(routes, ['trade'], readItinerarySort()))).toEqual(['Boucle 10', 'boucle 2'])
    expect(visibleItineraries(routes, ['trade', 'exobiology'], readItinerarySort())).toHaveLength(3)
    expect(visibleItineraries(routes, ['travel'], readItinerarySort())).toEqual([])
  })

  it("trie par nom (2 avant 10) et par date d'import, sans modifier la liste reçue", () => {
    expect(names(visibleItineraries(routes, [], { key: 'name', descending: false }))).toEqual(['Atlas', 'boucle 2', 'Boucle 10'])
    expect(names(visibleItineraries(routes, [], { key: 'createdAt', descending: true }))).toEqual(['boucle 2', 'Atlas', 'Boucle 10'])
    expect(names(routes)).toEqual(['Boucle 10', 'boucle 2', 'Atlas'])
  })

  it('retient le tri, ignore une valeur inconnue', () => {
    saveItinerarySort({ key: 'name', descending: false })
    expect(readItinerarySort()).toEqual({ key: 'name', descending: false })
    storage.set('itinerary_sort', '{"key":"autre"}')
    expect(readItinerarySort()).toEqual({ key: 'updatedAt', descending: true })
    storage.set('itinerary_sort', 'illisible')
    expect(readItinerarySort()).toEqual({ key: 'updatedAt', descending: true })
  })
})

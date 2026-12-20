import { beforeEach, describe, expect, it, vi } from 'vitest'
import { isRoutePaused, setRoutePaused } from './itineraryPausedRoutes'

const storage = new Map<string, string>()
vi.stubGlobal('localStorage', {
  getItem: (key: string) => storage.get(key) ?? null,
  setItem: (key: string, value: string) => { storage.set(key, value) },
  removeItem: (key: string) => { storage.delete(key) },
})

beforeEach(() => storage.clear())

describe("routes en pause d'avant le renommage de Road to Riches", () => {
  it("relit l'ancienne clé tant que la nouvelle n'existe pas", () => {
    storage.set('r2r_paused_routes', JSON.stringify(['a']))

    expect(isRoutePaused('a')).toBe(true)
  })

  it("passe sous la nouvelle clé à la première écriture et efface l'ancienne", () => {
    storage.set('r2r_paused_routes', JSON.stringify(['a']))

    setRoutePaused('b', true)

    expect(JSON.parse(storage.get('itinerary_paused_routes') ?? '[]')).toEqual(['a', 'b'])
    expect(storage.has('r2r_paused_routes')).toBe(false)
  })
})

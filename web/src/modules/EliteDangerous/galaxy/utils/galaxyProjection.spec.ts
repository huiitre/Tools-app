import { describe, expect, it } from 'vitest'
import { galaxyToMap, lyToMap } from './galaxyProjection'

describe('projection sur la carte des régions', () => {
  it('place Sagittarius A* au centre de la carte et Sol plus bas', () => {
    const centre = galaxyToMap(25.2, 25900)
    expect(centre.left).toBeCloseTo(0.495, 3)
    expect(centre.top).toBeCloseTo(0.505, 3)
    const sol = galaxyToMap(0, 0)
    expect(sol.left).toBeCloseTo(0.495, 3)
    expect(sol.top).toBeCloseTo(0.761, 3)
  })

  it('convertit une distance', () => {
    expect(lyToMap(4096 / 83)).toBeCloseTo(1 / 2048, 8)
  })
})

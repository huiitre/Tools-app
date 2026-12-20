import { describe, expect, it } from 'vitest'
import { bodyValueAfterMapping, firstMappingPossible } from './bodyValue'
import { planetK, planetValue } from '@/modules/EliteDangerous/exploration/utils/cartographicValue'
import type { SystemBody } from '../types/system.types'

const details = (massEm: number | null) => ({
  parents: [], luminosity: null, atmosphereType: null, atmosphere: null, atmosphereComposition: [], gravity: null,
  temperatureK: null, pressure: null, volcanism: null, materials: [], orbitalPeriodS: null, wasFootfalled: null, massEm, stellarMass: null,
})
const body = (over: Partial<SystemBody>): SystemBody => ({
  bodyId: 1, name: 'S 1', shortName: '1', kind: 'planet', type: 'Water world', distanceLs: 10, landable: false, terraformable: true,
  wasDiscovered: true, wasMapped: true, biologicalSignals: 0, geologicalSignals: 0, genera: [], details: details(0.5), organics: [], knownFrom: null, ...over,
})

describe('valeur d\'un astre', () => {
  it('compte le DSS, et le bonus de premier cartographe quand personne ne l\'a fait', () => {
    const k = planetK('Water world', true)
    const known = planetValue(k, 0.5, { firstDiscoverer: false, mapped: true, firstMapped: false, efficient: true, odyssey: true })
    expect(bodyValueAfterMapping(body({}))).toBe(known)
    expect(bodyValueAfterMapping(body({ wasMapped: false }))!).toBeGreaterThan(known * 2)
    expect(firstMappingPossible(body({ wasMapped: false }))).toBe(true)
    expect(firstMappingPossible(body({ kind: 'star', wasMapped: false }))).toBe(false)
  })

  it('rien avant le scan', () => {
    expect(bodyValueAfterMapping(body({ details: null }))).toBeNull()
  })
})

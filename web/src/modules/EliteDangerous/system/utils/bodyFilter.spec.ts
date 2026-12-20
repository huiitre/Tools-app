import { describe, expect, it } from 'vitest'
import { bodyMatches } from './bodyFilter'
import type { BodyDetails, SystemBody } from '@/modules/EliteDangerous/system/types/system.types'
import type { BodyExobiology, ExobioLine } from '@/modules/EliteDangerous/exobiology/types/exobiology.types'

const details: BodyDetails = {
  parents: [], luminosity: null, atmosphereType: null, atmosphere: null, atmosphereComposition: [], gravity: null,
  temperatureK: null, pressure: null, volcanism: null, materials: [], orbitalPeriodS: null, wasFootfalled: false, massEm: null, stellarMass: null,
}

function body(overrides: Partial<SystemBody>): SystemBody {
  return {
    bodyId: 1, name: 'S 1', shortName: '1', kind: 'planet', type: 'Icy body', distanceLs: 10, landable: true,
    terraformable: false, wasDiscovered: true, wasMapped: true, biologicalSignals: 0, geologicalSignals: 0, genera: [],
    details, organics: [], knownFrom: null, ...overrides,
  }
}

const line: ExobioLine = { genus: 'Stratum', species: 'Stratum Tectonicas', state: 'probable', likelihood: 0.03, payout: 1, expectedValue: 1, colour: null, samples: 0, bonus: false }
const exobio = (lines: ExobioLine[]): BodyExobiology => ({ lines, maskedFavourites: [], signals: 1 })

describe('filtre des astres', () => {
  it('sans catégorie cochée, garde tout', () => {
    expect(bodyMatches(body({}), undefined, [])).toBe(true)
  })

  it('garde un astre au moins dans une catégorie cochée', () => {
    expect(bodyMatches(body({ geologicalSignals: 2 }), undefined, ['bio', 'geo'])).toBe(true)
    expect(bodyMatches(body({ terraformable: true }), undefined, ['terraformable'])).toBe(true)
    expect(bodyMatches(body({ type: 'Water world' }), undefined, ['notable'])).toBe(true)
    expect(bodyMatches(body({ type: 'Rocky body' }), undefined, ['notable', 'geo'])).toBe(false)
  })

  it('biologie : une espèce cochée possible suffit, même à 3 %', () => {
    expect(bodyMatches(body({ biologicalSignals: 1 }), exobio([line]), ['bio'])).toBe(true)
  })

  it('biologie : masque un astre dont toutes les espèces sont décochées, garde un astre pas encore scanné', () => {
    expect(bodyMatches(body({ biologicalSignals: 1 }), exobio([]), ['bio'])).toBe(false)
    expect(bodyMatches(body({ biologicalSignals: 1, details: null }), exobio([]), ['bio'])).toBe(true)
  })
})

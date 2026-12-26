import { describe, expect, it } from 'vitest'
import { compassSeries, isMeasurable, nearestDistanceM, nearestTurn, recordSample, sampleMarks, surfaceDistanceM } from './sampling'
import type { OrganicSampleScan, SurfacePosition } from '@/modules/EliteDangerous/exobiology/types/exobiology.types'

const RADIUS = 2658222.25
const BODY = 'Eafots CW-E d11-8 4'
const stratum = (scanType: OrganicSampleScan['scanType'], speciesSymbol = '$Codex_Ent_Stratum_07_Name;'): OrganicSampleScan =>
  ({ scanType, systemAddress: 1, bodyId: 4, speciesSymbol, speciesLabel: 'Stratum Tectonicas' })
const at = (latitude: number, longitude: number, heading = 0): SurfacePosition => ({ bodyName: BODY, latitude, longitude, heading, radiusM: RADIUS })
// Mètres vers le nord, convertis en degrés de latitude.
const north = (metres: number) => metres / RADIUS * 180 / Math.PI

describe('prélèvements', () => {
  it('mesure la distance au sol', () => {
    expect(surfaceDistanceM({ latitude: 0, longitude: 0 }, { latitude: 1, longitude: 0 }, RADIUS)).toBeCloseTo(RADIUS * Math.PI / 180, 3)
  })

  it('ouvre une série au Log avec la distance de colonie du genre, la poursuit, la termine à l\'analyse', () => {
    let series = recordSample(null, stratum('Log'), at(26.64, -105.19))
    expect(series).toMatchObject({ species: 'Stratum Tectonicas', stage: 1, bodyName: BODY, colonyRangeM: 500 })
    series = recordSample(series, stratum('Sample'), at(26.65, -105.19))
    expect(series).toMatchObject({ stage: 2 })
    expect(series?.points).toHaveLength(2)
    series = recordSample(series, stratum('Sample'), at(26.66, -105.19))
    expect(series).toMatchObject({ stage: 3 })
    expect(recordSample(series, stratum('Analyse'), at(26.66, -105.19))).toBeNull()
  })

  it('repart de zéro sur une autre espèce', () => {
    const series = recordSample(recordSample(null, stratum('Log'), at(0, 0)), stratum('Sample', '$Codex_Ent_Bacterial_01_Name;'), at(0, 0))
    expect(series?.speciesSymbol).toBe('$Codex_Ent_Bacterial_01_Name;')
    expect(series?.points).toHaveLength(1)
  })

  it('ne mesure rien sans position du prélèvement ni hors de son astre', () => {
    const unknown = recordSample(null, stratum('Log'), null)!
    expect(isMeasurable(unknown, at(0, 0))).toBe(false)
    const known = recordSample(null, stratum('Log'), at(0, 0))!
    expect(isMeasurable(known, { ...at(0, 0), bodyName: 'Ailleurs' })).toBe(false)
    expect(isMeasurable(known, at(0, 0))).toBe(true)
  })

  it('place les prélèvements selon le cap : devant en haut', () => {
    const series = recordSample(null, stratum('Log'), at(north(100), 0))!
    const facingNorth = sampleMarks(series, at(0, 0, 0))[0]
    expect(facingNorth.x).toBeCloseTo(0, 3)
    expect(facingNorth.y).toBeCloseTo(100, 3)
    const facingEast = sampleMarks(series, at(0, 0, 90))[0]
    expect(facingEast.x).toBeCloseTo(-100, 3)
    expect(facingEast.y).toBeCloseTo(0, 3)
    expect(nearestDistanceM([facingNorth])).toBeCloseTo(100, 3)
  })
})

describe('boussole près de l\'astre', () => {
  const series = recordSample(null, stratum('Log'), null)

  it('s\'affiche sur l\'astre de la série', () => {
    expect(compassSeries(series, 4, 1)).toBe(series)
  })

  it('disparaît quand le commandant quitte l\'astre ou le système', () => {
    expect(compassSeries(series, null, 1)).toBeNull()
    expect(compassSeries(series, 7, 1)).toBeNull()
    expect(compassSeries(series, 4, 2)).toBeNull()
  })
})

describe('3 prélèvements sans analyse', () => {
  const two = recordSample(recordSample(null, stratum('Log'), null), stratum('Sample'), null)
  const three = recordSample(two, stratum('Sample'), null)

  it('reste affichée hors de l\'astre et du système, jusqu\'à l\'analyse', () => {
    expect(compassSeries(two, null, 2)).toBeNull()
    expect(compassSeries(three, null, 2)).toBe(three)
  })
})

describe('rotation du nord', () => {
  it('tourne par le plus court chemin, sans revenir sur un tour complet', () => {
    expect(nearestTurn(-359, -1)).toBe(-361)
    expect(nearestTurn(0, -90)).toBe(-90)
    expect(nearestTurn(10, 350)).toBe(-10)
    expect(nearestTurn(720, 0)).toBe(720)
  })
})

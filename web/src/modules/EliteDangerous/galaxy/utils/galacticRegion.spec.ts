import { describe, expect, it } from 'vitest'
import { regionAt, regionOfSystem } from './galacticRegion'

// Systèmes réels du journal, avec la région donnée par le jeu dans CodexEntry ($Codex_RegionName_N;).
const CODEX: [string, number, number][] = [
  ['NGC 3532 Sector EN-J c9-9', 2560035427170, 18],
  ['Prieluia CN-S c17-58', 16026972461466, 9],
  ['Synookio SO-I b9-0', 671759808593, 10],
  ['Pueloe LO-Z c13-89', 24548120468858, 5],
  ['Dryau Aowsy HI-B c13-2015', 553962969244018, 2],
  ['Zuni QJ-I c9-3249', 893162239305042, 1],
  ['Oochoss TZ-H c25-0', 79557136858, 33],
]

describe('région galactique', () => {
  it.each(CODEX)('donne la région du jeu pour %s', (_name, systemAddress, region) => {
    expect(regionOfSystem(systemAddress)).toBe(region)
  })

  it('situe Sol, Sagittarius A* et Beagle Point', () => {
    expect(regionAt(0, 0)).toBe(18)
    expect(regionAt(25.2, 25900)).toBe(1)
    expect(regionAt(-1111.6, 65269.8)).toBe(40)
  })

  it('rend 0 hors de la galaxie', () => {
    expect(regionAt(-60000, 0)).toBe(0)
    expect(regionAt(0, 90000)).toBe(0)
  })
})

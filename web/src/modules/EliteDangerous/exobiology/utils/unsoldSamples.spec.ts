import { describe, expect, it } from 'vitest'
import { sellSamples, unsoldReminder, unsoldTotal } from './unsoldSamples'
import type { UnsoldSample } from '@/modules/EliteDangerous/exobiology/types/exobiology.types'

const TECTONICAS = '$Codex_Ent_Stratum_07_Name;'
const sample = (bodyName: string, bonusExpected: boolean, speciesSymbol = TECTONICAS): UnsoldSample =>
  ({ speciesSymbol, species: 'Stratum Tectonicas', bodyName, value: 19_010_800, bonusExpected })
const station = (services: string[]) => ({ marketId: 1, name: 'Gare', type: 'Coriolis', services })

describe('analyses non vendues', () => {
  it('une vente retire une analyse par espèce vendue, d\'abord celle dont le ×5 correspond', () => {
    const left = sellSamples([sample('A', false), sample('B', true)], [{ speciesSymbol: TECTONICAS.toUpperCase(), speciesLabel: 'Stratum Tectonicas', bonus: true }])
    expect(left.map(item => item.bodyName)).toEqual(['A'])
  })

  it('retrouve l\'espèce par son nom quand la vente n\'a pas de symbole, et ignore une espèce inconnue', () => {
    const left = sellSamples([sample('A', false)], [
      { speciesSymbol: '', speciesLabel: 'stratum tectonicas', bonus: false },
      { speciesSymbol: '$Codex_Ent_Bacterial_01_Name;', speciesLabel: 'Bacterium Aurasus', bonus: false },
    ])
    expect(left).toEqual([])
  })

  it('compte le ×5 et ne rappelle qu\'à quai d\'une station Vista Genomics', () => {
    const samples = [sample('A', true), sample('B', false)]
    expect(unsoldTotal(samples)).toBe(19_010_800 * 6)
    expect(unsoldReminder(station(['vistagenomics']), samples)).toEqual({ count: 2, total: 19_010_800 * 6 })
    expect(unsoldReminder(station(['exploration']), samples)).toBeNull()
    expect(unsoldReminder(null, samples)).toBeNull()
    expect(unsoldReminder(station(['vistagenomics']), [])).toBeNull()
  })
})

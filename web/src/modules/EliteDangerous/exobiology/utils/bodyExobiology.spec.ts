import { describe, expect, it } from 'vitest'
import type { ExobioLine } from '@/modules/EliteDangerous/exobiology/types/exobiology.types'
import { maskedFavourites } from './bodyExobiology'
import { speciesInGenus } from './exobioKnowledge'

const line = (species: string, likelihood: number): ExobioLine => ({
  genus: species.split(' ')[0],
  species,
  state: 'confirmed',
  likelihood,
  payout: 0,
  expectedValue: 0,
  colour: null,
  samples: 0,
  bonus: false,
})

const STRATUM_HIDDEN = ['Stratum Araneamus', 'Stratum Frigus']

describe('maskedFavourites', () => {
  it('garde l\'espèce masquée plus probable que celle affichée (AB 5 a : Cucumisis 11 %, Araneamus masqué)', () => {
    const result = maskedFavourites([line('Stratum Cucumisis', 0.11)], [line('Stratum Araneamus', 0.85)], STRATUM_HIDDEN)

    expect(result.map(item => item.species)).toEqual(['Stratum Araneamus'])
  })

  it('ne montre rien quand l\'espèce affichée est déjà la plus probable', () => {
    const result = maskedFavourites([line('Stratum Cucumisis', 0.6)], [line('Stratum Araneamus', 0.3)], STRATUM_HIDDEN)

    expect(result).toEqual([])
  })

  it('ne garde que la plus probable des espèces masquées d\'un genre', () => {
    const result = maskedFavourites(
      [line('Stratum Cucumisis', 0.05)],
      [line('Stratum Frigus', 0.2), line('Stratum Araneamus', 0.7)],
      STRATUM_HIDDEN,
    )

    expect(result.map(item => item.species)).toEqual(['Stratum Araneamus'])
  })

  it('montre la favorite d\'un genre coché dont aucune espèce affichée n\'est possible sur l\'astre', () => {
    const result = maskedFavourites([], [line('Stratum Araneamus', 0.8)], STRATUM_HIDDEN)

    expect(result.map(item => item.species)).toEqual(['Stratum Araneamus'])
  })

  it('ignore un genre dont aucune espèce n\'est cochée', () => {
    const allStratum = speciesInGenus('Stratum').map(species => species.name)

    const result = maskedFavourites([], [line('Stratum Araneamus', 0.8)], allStratum)

    expect(result).toEqual([])
  })

  it('traite chaque genre à part (AB 9 g : Stratum et Recepta)', () => {
    const result = maskedFavourites(
      [line('Stratum Cucumisis', 0.02), line('Recepta Deltahedronix', 0.02)],
      [line('Stratum Araneamus', 0.9), line('Recepta Umbrux', 0.9)],
      [...STRATUM_HIDDEN, 'Recepta Umbrux'],
    )

    expect(result.map(item => item.species)).toEqual(['Stratum Araneamus', 'Recepta Umbrux'])
  })
})

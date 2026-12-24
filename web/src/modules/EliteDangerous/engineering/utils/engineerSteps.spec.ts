import { describe, expect, it } from 'vitest'
import type { EngineerCard } from '../types/engineering.types'
import { remainingSteps } from './engineerSteps'

function card(name: string, step: string, change: Partial<EngineerCard> = {}): EngineerCard {
  return {
    name, step, system: null, base: null, permitRequired: false, odyssey: false, distance: 0, progress: null, rank: null,
    referrers: [], meeting: null, unlock: null, reputation: null, unlockItems: [], ...change,
  }
}

describe('étapes restantes chez un ingénieur', () => {
  it('ne donne que ce qui reste, avec les objets demandés et le stock', () => {
    const items = [{ symbol: 'painite', name: 'Painite', nameFr: null, needed: 10, owned: 3 }]
    expect(remainingSteps(card('Selene Jean', 'DONE'), [])).toEqual([])
    expect(remainingSteps(card('Selene Jean', 'UNLOCK', { unlockItems: items }), [])).toEqual(['Fournir 10 Painite (3 à bord)'])
    expect(remainingSteps(card('Selene Jean', 'DISCOVER', { unlockItems: items, referrers: ['Tod'] }), [])).toEqual([
      'Atteindre le rang 3 ou 4 chez Tod', 'Avoir miné au moins 500 tonnes de minerai', 'Fournir 10 Painite (3 à bord)',
    ])
  })

  it('demande le service du précédent pour un ingénieur à pied', () => {
    const domino = card('Domino Green', 'MEET', { odyssey: true })
    expect(remainingSteps(card('Kit Fowler', 'DISCOVER', { odyssey: true, referrers: ['Domino Green'] }), [domino])[0])
      .toBe('Domino Green : fournir 5 Push')
  })

  it('garde le texte anglais d\'un ingénieur sans traduction', () => {
    expect(remainingSteps(card('Nouveau', 'MEET', { meeting: 'Do this.', unlock: 'Give that.' }), [])).toEqual(['Do this.', 'Give that.'])
  })
})

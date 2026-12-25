import { describe, expect, it } from 'vitest'
import { ATMOSPHERES, SUBTYPES, VOLCANISM_TYPES, atmosphereLabel, subtypeLabel, volcanismLabel } from './bodyChoices'
import { cleanCriteria, emptyCriteria, sameFilters } from './bodySearchCriteria'

describe('critères de recherche', () => {
  it('un champ vidé ne filtre plus', () => {
    const typed = { ...emptyCriteria(), origin: '  ', updatedBefore: '', gravity: { min: '' as unknown as number, max: 0.4 } }
    const clean = cleanCriteria(typed)
    expect(clean.origin).toBeNull()
    expect(clean.updatedBefore).toBeNull()
    expect(clean.gravity).toEqual({ min: null, max: 0.4 })
  })

  it('départ et arrivée ne changent pas une recherche enregistrée', () => {
    expect(sameFilters(emptyCriteria(), { ...emptyCriteria(), origin: 'Sol' })).toBe(true)
    expect(sameFilters(emptyCriteria(), { ...emptyCriteria(), radius: 50 })).toBe(false)
  })
})

describe('libellés français', () => {
  it('toutes les valeurs de Spansh sont là, une seule fois, et traduites', () => {
    expect([SUBTYPES, ATMOSPHERES, VOLCANISM_TYPES].map(choices => new Set(choices).size)).toEqual([61, 78, 22])
    const kept = [...SUBTYPES.filter(value => subtypeLabel(value) === value), ...VOLCANISM_TYPES.filter(value => volcanismLabel(value) === value)]
    expect(kept).toEqual([])
    expect(ATMOSPHERES.filter(value => atmosphereLabel(value) === value)).toEqual(['Argon'])
  })

  it('compose densité et gaz', () => {
    expect(atmosphereLabel('Hot thick Argon-rich')).toBe('Riche en argon (chaude et épaisse)')
    expect(atmosphereLabel('Thin Sulphur dioxide')).toBe('Dioxyde de soufre (fine)')
    expect(volcanismLabel('Minor Water Geysers')).toBe("Geysers d'eau, faible")
  })
})

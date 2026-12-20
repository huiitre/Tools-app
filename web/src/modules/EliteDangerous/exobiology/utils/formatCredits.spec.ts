import { describe, expect, it } from 'vitest'
import { formatCredits } from './formatCredits'

describe('crédits abrégés', () => {
  it('passe en millions puis en milliers', () => {
    expect(formatCredits(19_010_800)).toBe('19,0 M')
    expect(formatCredits(850_400)).toBe('850 k')
    expect(formatCredits(0)).toBe('0')
  })
})

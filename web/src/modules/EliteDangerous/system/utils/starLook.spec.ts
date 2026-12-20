import { describe, expect, it } from 'vitest'
import { starTone, starWord } from './starLook'

describe("aspect d'une étoile", () => {
  it('donne la teinte de la famille, géantes et naines comprises', () => {
    expect(['O', 'K_OrangeGiant', 'M_RedSuperGiant', 'DA', 'N', 'H', 'TTS', 'T', 'WC'].map(starTone))
      .toEqual(['blue', 'orange', 'red', 'dwarf', 'neutron', 'black', 'orange', 'brown', 'blue'])
  })

  it("dit ce que l'étoile change pour le saut", () => {
    expect(starWord('K', true)).toEqual({ label: 'Écopable', risk: 'ok' })
    expect(starWord('N', false).risk).toBe('neutron')
    expect(starWord('DA', false).label).toBe('Naine blanche')
    expect(starWord('T', false)).toEqual({ label: 'Non écopable', risk: 'warn' })
  })
})

import { describe, expect, it } from 'vitest'
import ids from '../data/inaraModules.json'
import { inaraSearchUrl } from './inaraSearch'

describe('recherche Inara', () => {
  it('porte tous les modules connus d\'Inara et le système', () => {
    const url = new URL(inaraSearchUrl(['int_powerplant_size8_class5', 'hpt_mining_abrblstr_fixed_small', 'inconnu'], ids, 'Plaa Eurk LP-J b50-0', false)!)

    expect(url.searchParams.getAll('pa3[]')).toEqual(['8065', '129773'])
    expect(url.searchParams.get('ps1')).toBe('Plaa Eurk LP-J b50-0')
    expect(url.searchParams.get('pi2')).toBe('1')
  })

  it('garde les fleet carriers à la demande, et se tait si aucun module n\'est connu', () => {
    expect(inaraSearchUrl(['hpt_causticsinklauncher_turret_tiny'], ids, 'Sol', true)).not.toContain('pi2=')
    expect(inaraSearchUrl(['inconnu'], ids, 'Sol', false)).toBeNull()
  })
})

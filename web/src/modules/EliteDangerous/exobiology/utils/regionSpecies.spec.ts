import { describe, expect, it } from 'vitest'
import { allSpecies, findSpecies } from './exobioKnowledge'
import { dependsOnRegion, possibleInRegion, regionSpecies } from './regionSpecies'

// Données réelles (species.json d'Elite Nexus) ; régions : 18 Inner Orion Spur (la bulle), 33 Elysian Shore.
const species = (name: string) => {
  const found = findSpecies(name)
  if (!found) throw new Error(name)
  return found
}

describe('espèces selon la région galactique', () => {
  it('distingue les espèces régionales des autres', () => {
    expect(dependsOnRegion(species('Stratum Cucumisis'))).toBe(true)
    expect(dependsOnRegion(species('Stratum Tectonicas'))).toBe(false)
    // Un seul de ses jeux de règles fixe une région : possible partout.
    expect(dependsOnRegion(species('Caeruleum Sinuous Tubers'))).toBe(false)
  })

  it('dit où une espèce est possible', () => {
    expect(possibleInRegion(species('Stratum Cucumisis'), 18)).toBe(true)
    expect(possibleInRegion(species('Stratum Cucumisis'), 33)).toBe(false)
    // Règle « partout sauf » : Osseus Pellebantus est interdit dans le bras de Persée et ses voisins.
    expect(possibleInRegion(species('Osseus Pellebantus'), 33)).toBe(false)
    expect(possibleInRegion(species('Osseus Pellebantus'), 18)).toBe(true)
  })

  it('range par genre, la plus chère d\'abord', () => {
    const genera = regionSpecies(allSpecies(), 18)
    expect(genera.map(g => g.genus)).toEqual([...genera.map(g => g.genus)].sort())
    const stratum = genera.find(g => g.genus === 'Stratum')!
    expect(stratum.possible[0].name).toBe('Stratum Cucumisis')
    expect([...stratum.possible, ...stratum.impossible].every(dependsOnRegion)).toBe(true)
  })
})

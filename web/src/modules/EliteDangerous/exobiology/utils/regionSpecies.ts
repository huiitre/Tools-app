import type { Species } from '@/modules/EliteDangerous/exobiology/types/exobiology.types'
import { regionOk } from '@/modules/EliteDangerous/exobiology/utils/bioPredict'

// Espèces dont la présence dépend de la région, rangées par genre : possibles ou impossibles dans une région donnée.
export interface RegionGenus {
  genus: string
  possible: Species[]
  impossible: Species[]
}

// Une espèce dépend de la région si chacun de ses jeux de règles en fixe une ; sinon elle est possible partout.
export function dependsOnRegion(species: Species): boolean {
  return species.rulesets.length > 0 && species.rulesets.every(rule => rule.regions !== null)
}

// Possible si au moins un jeu de règles accepte la région.
export function possibleInRegion(species: Species, regionId: number): boolean {
  return species.rulesets.some(rule => rule.regions === null || regionOk(rule.regions, regionId))
}

// Genres par ordre alphabétique, espèces de la plus chère à la moins chère.
export function regionSpecies(all: Species[], regionId: number): RegionGenus[] {
  const byGenus = new Map<string, RegionGenus>()
  const sorted = all.filter(dependsOnRegion).sort((a, b) => b.value - a.value || a.name.localeCompare(b.name))
  for (const species of sorted) {
    let genus = byGenus.get(species.genus)
    if (!genus) {
      genus = { genus: species.genus, possible: [], impossible: [] }
      byGenus.set(species.genus, genus)
    }
    if (possibleInRegion(species, regionId)) genus.possible.push(species)
    else genus.impossible.push(species)
  }
  return [...byGenus.values()].sort((a, b) => a.genus.localeCompare(b.genus))
}

import type { StoredModule } from '@/modules/EliteDangerous/ship/types/ship.types'
import type { BuildSheet, FittedModule } from '../types/outfitting.types'

// Module d'un projet absent de son vaisseau de départ. owned : déjà en réserve, avec les systèmes où il se trouve.
export interface NewModule {
  module: FittedModule
  count: number
  owned: number
  systems: string[]
}

const modulesOfSheet = (sheet: BuildSheet) => sheet.slots.flatMap(slot => slot.module ? [slot.module] : [])

// Comparés en nombre, pas par emplacement : un module déplacé ou amélioré autrement n'est pas nouveau.
export function newModules(sheet: BuildSheet, start: BuildSheet, stored: StoredModule[]): NewModule[] {
  const left = new Map<string, number>()
  for (const { key } of modulesOfSheet(start)) left.set(key, (left.get(key) ?? 0) + 1)

  const added = new Map<string, NewModule>()
  for (const module of modulesOfSheet(sheet)) {
    const remaining = left.get(module.key) ?? 0
    if (remaining > 0) {
      left.set(module.key, remaining - 1)
      continue
    }
    const known = added.get(module.key)
    if (known) known.count++
    else added.set(module.key, { module, count: 1, owned: 0, systems: [] })
  }

  // Le jeu ne distingue pas en réserve un module préconçu du module ordinaire de même symbole.
  return [...added.values()].map(line => {
    const found = line.module.preEngineered ? [] : stored.filter(candidate => candidate.item === line.module.item.toLowerCase()).slice(0, line.count)
    return { ...line, owned: found.length, systems: [...new Set(found.map(({ system }) => system ?? 'en transfert'))] }
  })
}

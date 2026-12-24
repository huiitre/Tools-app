import type { EngineeringFleet, WishlistLine } from '../types/engineering.types'
import type { BuildEngineering, BuildModule, BuildSheet, FittedModule, ShipBuild } from '../types/outfitting.types'
import { shipTypeLabel } from '@/modules/EliteDangerous/ship/utils/shipNames'

export function modulesOf(sheet: BuildSheet): BuildModule[] {
  return sheet.slots.flatMap(slot => slot.module
    ? [{ slot: slot.slot, module: slot.module.key, engineering: slot.module.engineering }]
    : [])
}

// Équipement avec un emplacement changé ; module null : emplacement vidé.
export function withSlot(modules: BuildModule[], slot: string, module: string | null, engineering: BuildEngineering | null): BuildModule[] {
  const others = modules.filter(entry => entry.slot !== slot)
  return module === null ? others : [...others, { slot, module, engineering }]
}

export function sameModules(a: BuildModule[], b: BuildModule[]): boolean {
  const sorted = (modules: BuildModule[]) => JSON.stringify([...modules].sort((x, y) => x.slot.localeCompare(y.slot)))
  return sorted(a) === sorted(b)
}

const MOUNTS: Record<string, string> = { Fixed: 'fixe', Gimballed: 'à cardan', Turreted: 'tourelle' }

// « 2F à cardan » pour une arme, « 6A » sinon.
export const moduleVariant = (module: FittedModule) =>
  `${module.class}${module.rating}${module.mount ? ` ${MOUNTS[module.mount] ?? module.mount}` : ''}`

export interface ModuleFamily {
  name: string
  english: string | null
  modules: FittedModule[]
}

// Modules d'un même nom regroupés, les plus grands d'abord ; search : dans le nom français ou anglais.
export function moduleFamilies(modules: FittedModule[], search: string): ModuleFamily[] {
  const wanted = search.trim().toLowerCase()
  const families = new Map<string, ModuleFamily>()
  for (const module of modules) {
    if (wanted && !`${module.nameFr ?? ''} ${module.name}`.toLowerCase().includes(wanted)) continue
    const known = families.get(module.name)
    if (known) known.modules.push(module)
    else families.set(module.name, { name: module.nameFr ?? module.name, english: module.nameFr ? module.name : null, modules: [module] })
  }
  return [...families.values()]
    .map(family => ({
      ...family,
      modules: [...family.modules].sort((a, b) => b.class - a.class || a.rating.localeCompare(b.rating) || (a.mount ?? '').localeCompare(b.mount ?? '')),
    }))
    .sort((a, b) => a.name.localeCompare(b.name, 'fr'))
}

// Vaisseau ou projet d'une ligne de wishlist.
export function lineShipLabel(line: WishlistLine, fleet: EngineeringFleet, builds: ShipBuild[]): string {
  if (line.buildId !== null) return `Projet ${builds.find(build => build.id === line.buildId)?.name ?? ''}`.trim()
  if (line.shipId === null) return 'Hors vaisseau'
  const ship = fleet.ships.find(candidate => candidate.shipId === line.shipId)
  if (!ship) return 'Vaisseau vendu'
  return `${shipTypeLabel(ship.type)}${ship.ident ? ` ${ship.ident}` : ''}`
}

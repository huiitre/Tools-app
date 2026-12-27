import { displayName } from '@/modules/EliteDangerous/shared/utils/displayName'
import type { FleetModule, FleetShip } from '@/modules/EliteDangerous/ship/types/ship.types'
import type { WishlistLine } from '../types/engineering.types'
import type { BuildEngineering, BuildModule, BuildSheet, BuildSlot, FittedModule, ShipBuild } from '../types/outfitting.types'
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
    else families.set(module.name, { name: displayName(module), english: module.nameFr ? module.name : null, modules: [module] })
  }
  return [...families.values()]
    .map(family => ({
      ...family,
      modules: [...family.modules].sort((a, b) => b.class - a.class || a.rating.localeCompare(b.rating) || (a.mount ?? '').localeCompare(b.mount ?? '')),
    }))
    .sort((a, b) => a.name.localeCompare(b.name, 'fr'))
}

// Emplacement de plusieurs vaisseaux du même modèle ; same : même module et même amélioration partout.
export interface ComparedSlot {
  slot: string
  same: boolean
  modules: (FittedModule | null)[]
}

const fittedKey = (module: FittedModule | null) => module
  && [module.key, module.engineering?.blueprint, module.engineering?.blueprint && module.engineering.grade, module.engineering?.experimental].join('|')

export function comparedSlots(sheets: BuildSheet[], category: string): ComparedSlot[] {
  return sheets[0].slots.filter(slot => slot.category === category).map(({ slot }) => {
    const modules = sheets.map(sheet => sheet.slots.find(candidate => candidate.slot === slot)?.module ?? null)
    return { slot, modules, same: modules.every(module => fittedKey(module) === fittedKey(modules[0])) }
  })
}

// module null : emplacement vide.
export interface ShipSlotRow {
  slot: string
  module: FleetModule | null
}

// Emplacements d'une catégorie avec leur module : le journal ne cite que les emplacements occupés, slots les donne tous.
// slots vide (vaisseau trop récent) : les modules du journal seuls.
export function shipSlotRows(modules: FleetModule[], slots: BuildSlot[], category: string): ShipSlotRow[] {
  const rows: ShipSlotRow[] = slots.filter(slot => slot.category === category)
    .map(slot => ({ slot: slot.slot, module: modules.find(module => module.slot === slot.slot) ?? null }))
  const others = modules.filter(module => module.category === category && !slots.some(slot => slot.slot === module.slot))
  return [...rows, ...others.map(module => ({ slot: module.slot, module }))]
}

export const ownedShipLabel = (ship: FleetShip): string => `${shipTypeLabel(ship.type)}${ship.ident ? ` ${ship.ident}` : ''}`

// Vaisseau possédé auquel un projet se compare ; null : vaisseau neuf, ou copié puis vendu.
export function sourceShipOf(build: ShipBuild, ships: FleetShip[]): FleetShip | null {
  return ships.find(ship => ship.shipId === build.sourceShipId && ship.modules !== null && ship.type.toLowerCase() === build.ship) ?? null
}

// Vaisseau ou projet d'une ligne de wishlist.
export function lineShipLabel(line: WishlistLine, ships: FleetShip[], builds: ShipBuild[]): string {
  if (line.buildId !== null) return `Projet ${builds.find(build => build.id === line.buildId)?.name ?? ''}`.trim()
  if (line.shipId === null) return 'Hors vaisseau'
  const ship = ships.find(candidate => candidate.shipId === line.shipId)
  return ship ? ownedShipLabel(ship) : 'Vaisseau vendu'
}

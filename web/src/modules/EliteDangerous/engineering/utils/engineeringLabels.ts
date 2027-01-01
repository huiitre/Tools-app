import type { EngineerStanding } from '@/modules/EliteDangerous/commander/types/commander.types'
import { gameText, listText } from '@/modules/EliteDangerous/gameTexts/gameText'
import { MATERIAL_FAMILIES } from '@/modules/EliteDangerous/shared/utils/materialFamilies'
import type { FleetModule } from '@/modules/EliteDangerous/ship/types/ship.types'
import type { Blueprint, CraftKey, LineEngineer, WishlistLine } from '../types/engineering.types'

// Emplacements faits pour un seul type de module : ils en portent le nom.
const MODULE_SLOTS: Record<string, string> = {
  PowerPlant: 'Power Plant',
  MainEngines: 'Thrusters',
  FrameShiftDrive: 'Frame Shift Drive',
  LifeSupport: 'Life Support',
  PowerDistributor: 'Power Distributor',
  Radar: 'Sensors',
  FuelTank: 'Fuel Tank',
}

// Emplacements réservés à un usage, propres à quelques vaisseaux.
const RESERVED_SLOTS = ['Military', 'Cargo', 'Passenger', 'LimpetController', 'FighterBay']

const HARDPOINT_SIZES: Record<string, string> = { Huge: 'énorme', Large: 'grande', Medium: 'moyenne', Small: 'petite' }

// Emplacement du journal (Loadout.Modules[].Slot) en français : « Slot03_Size5 » → « Optionnel 3 (taille 5) ».
// size : plus grand module accepté, à donner quand le nom du jeu ne le dit pas.
export function slotLabel(slot: string, size: number | null = null): string {
  const upTo = size === null ? '' : ` (taille ${size})`
  // Un blindage n'a pas de taille.
  if (slot === 'Armour') return moduleTypeLabel('Armour')
  if (MODULE_SLOTS[slot]) return moduleTypeLabel(MODULE_SLOTS[slot]) + upTo
  const hardpoint = /^(Huge|Large|Medium|Small)Hardpoint(\d+)$/.exec(slot)
  if (hardpoint) return `Arme ${HARDPOINT_SIZES[hardpoint[1]]} ${hardpoint[2]}`
  const utility = /^TinyHardpoint(\d+)$/.exec(slot)
  if (utility) return `Utilitaire ${utility[1]}`
  const optional = /^Slot(\d+)_Size(\d+)$/.exec(slot)
  if (optional) return `Optionnel ${Number(optional[1])} (taille ${optional[2]})`
  const mining = /^(Large|Medium|Small)MiningHardpoint(\d+)$/.exec(slot)
  if (mining) return `Minage ${HARDPOINT_SIZES[mining[1]]} ${mining[2]}`
  const reserved = /^([A-Za-z]+?)(\d+)$/.exec(slot)
  if (reserved && RESERVED_SLOTS.includes(reserved[1])) return `${listText('slot', reserved[1])} ${Number(reserved[2])}${upTo}`
  return slot
}

// Groupes d'affichage, dans l'ordre du panneau d'équipement du jeu ; les modules sans catégorie (cosmétiques) n'y sont pas.
export const MODULE_GROUPS = [
  { category: 'hardpoint', label: 'Armes', icon: 'mdi-crosshairs' },
  { category: 'utility', label: 'Utilitaires', icon: 'mdi-shield-outline' },
  { category: 'standard', label: 'Modules principaux', icon: 'mdi-engine-outline' },
  { category: 'internal', label: 'Modules optionnels', icon: 'mdi-puzzle-outline' },
]

// Même liste pour l'équipement sur deux colonnes : armes et principaux d'un côté, utilitaires et optionnels de l'autre.
export const EQUIPMENT_GROUPS = ['hardpoint', 'standard', 'utility', 'internal']
  .map(category => MODULE_GROUPS.find(group => group.category === category)!)

export function moduleLabel(module: FleetModule): string {
  const size = module.class !== null && module.rating ? ` ${module.class}${module.rating}` : ''
  return `${module.nameFr ?? module.name ?? module.item}${size}`
}

export const moduleTypeLabel = (target: string): string => listText('module_type', target)

// Nom affiché d'un plan ou d'un effet expérimental ; son nom anglais, qui l'identifie partout ailleurs, tant qu'il n'est pas traduit.
export const blueprintLabel = (blueprint: Blueprint): string =>
  (blueprint.journalCodes.length > 0 ? gameText(blueprint.journalCodes[0]) : null) ?? blueprint.name

// Même nom, pour une amélioration citée par son type de module et son nom anglais ou, à défaut, son code du journal.
export function improvementLabel(blueprints: Blueprint[], target: string | null, name: string): string {
  const known = blueprints.find(blueprint => blueprint.target === target && blueprint.name === name)
  return known ? blueprintLabel(known) : gameText(name) ?? name
}

// « Blindage : Blindage lourd » ; l'effet expérimental seul quand la ligne n'a pas de plan.
export const lineLabel = (line: WishlistLine, blueprints: Blueprint[]): string =>
  `${moduleTypeLabel(line.target)} : ${improvementLabel(blueprints, line.target, line.blueprint ?? line.experimental ?? '')}`

// Valeur du journal pour un ingénieur débloqué.
const UNLOCKED = 'Unlocked'

export const isUnlocked = (standing: EngineerStanding | undefined): boolean => standing?.progress === UNLOCKED

// Où en est le commandant avec un ingénieur : « Débloqué, rang 5 », « Invité »… ; « Inconnu » s'il ne l'a jamais croisé.
export function standingLabel(standing: EngineerStanding | undefined): string {
  if (!standing) return 'Inconnu'
  if (standing.progress === UNLOCKED && standing.rank !== null) return `Débloqué, rang ${standing.rank}`
  return progressLabel(standing.progress)
}

function progressLabel(progress: string): string {
  switch (progress) {
    case UNLOCKED: return 'Débloqué'
    case 'Invited': return 'Invité'
    case 'Acquainted': return 'Rencontré'
    case 'Known': return 'Connu'
    case 'Barred': return 'Banni'
    default: return progress
  }
}

// Ingénieur d'une ligne de wishlist : son nom seul s'il est prêt, sinon ce qui manque (« Elvira Martuuk · rang 4 sur 5 »).
export function lineEngineerLabel(engineer: LineEngineer, topGrade: number | null): string {
  if (engineer.ready) return engineer.name
  if (engineer.progress === UNLOCKED) return `${engineer.name} · rang ${engineer.rank ?? 0} sur ${topGrade}`
  return `${engineer.name} · ${engineer.progress === null ? 'inconnu' : progressLabel(engineer.progress).toLowerCase()}`
}

// Tout ce qu'une recette peut demander.
export const SHOPPING_FAMILIES = [
  ...MATERIAL_FAMILIES,
  { family: 'MICRO_RESOURCE', label: 'À pied', icon: 'mdi-account-hard-hat' },
  { family: 'COMMODITY', label: 'Marchandises', icon: 'mdi-package-variant-closed' },
  { family: 'RARE_COMMODITY', label: 'Marchandises rares', icon: 'mdi-package-variant-closed' },
]

// Catégories de recettes hors modules de vaisseau.
export const CRAFT_KINDS = [
  { kind: 'SUIT_WEAPON_UPGRADE', label: 'Combinaisons et armes' },
  { kind: 'ON_FOOT_MODIFICATION', label: 'Modifications à pied' },
  { kind: 'SYNTHESIS', label: 'Synthèse' },
  { kind: 'TECHNOLOGY_BROKER', label: 'Courtiers en technologie' },
]

const SYNTHESIS_GRADES = ['Basique', 'Standard', 'Premium']

export const craftTargetLabel = (target: string): string => listText('craft_target', target)

export function craftGradeLabel(craft: CraftKey): string {
  if (craft.grade === null) return ''
  return craft.kind === 'SYNTHESIS' ? SYNTHESIS_GRADES[craft.grade - 1] : `G${craft.grade}`
}

// Titre sous lequel une recette est rangée : la combinaison ou l'arme améliorée, sinon ce que vise la recette.
export function craftGroup(craft: CraftKey): string {
  return craft.kind === 'SUIT_WEAPON_UPGRADE' ? craft.name : craftTargetLabel(craft.target)
}

// Nom d'une recette sous son titre ; une synthèse sans bonus s'appelle « None » dans les données.
export function craftName(craft: CraftKey): string {
  if (craft.kind === 'SUIT_WEAPON_UPGRADE') return `Passer au grade ${craft.grade}`
  return craft.name === 'None' ? 'Sans bonus' : craft.name
}

import type { EngineerStanding } from '@/modules/EliteDangerous/commander/types/commander.types'
import { MATERIAL_FAMILIES } from '@/modules/EliteDangerous/shared/utils/materialFamilies'
import type { FleetModule } from '@/modules/EliteDangerous/ship/types/ship.types'
import type { CraftKey, LineEngineer, WishlistLine } from '../types/engineering.types'

const SLOTS: Record<string, string> = {
  Armour: 'Blindage',
  PowerPlant: 'Générateur',
  MainEngines: 'Propulseurs',
  FrameShiftDrive: 'Réacteur FSD',
  LifeSupport: 'Support vital',
  PowerDistributor: 'Répartiteur',
  Radar: 'Capteurs',
  FuelTank: 'Réservoir',
}

// Emplacements réservés à un usage, propres à quelques vaisseaux.
const RESERVED_SLOTS: Record<string, string> = {
  Military: 'Militaire',
  Cargo: 'Soute',
  Passenger: 'Cabine',
  LimpetController: 'Contrôleur de drones',
  FighterBay: 'Hangar',
}

const HARDPOINT_SIZES: Record<string, string> = { Huge: 'énorme', Large: 'grande', Medium: 'moyenne', Small: 'petite' }

// Emplacement du journal (Loadout.Modules[].Slot) en français : « Slot03_Size5 » → « Optionnel 3 (taille 5) ».
// size : plus grand module accepté, à donner quand le nom du jeu ne le dit pas.
export function slotLabel(slot: string, size: number | null = null): string {
  const upTo = size === null ? '' : ` (taille ${size})`
  // Un blindage n'a pas de taille.
  if (slot === 'Armour') return SLOTS.Armour
  if (SLOTS[slot]) return SLOTS[slot] + upTo
  const hardpoint = /^(Huge|Large|Medium|Small)Hardpoint(\d+)$/.exec(slot)
  if (hardpoint) return `Arme ${HARDPOINT_SIZES[hardpoint[1]]} ${hardpoint[2]}`
  const utility = /^TinyHardpoint(\d+)$/.exec(slot)
  if (utility) return `Utilitaire ${utility[1]}`
  const optional = /^Slot(\d+)_Size(\d+)$/.exec(slot)
  if (optional) return `Optionnel ${Number(optional[1])} (taille ${optional[2]})`
  const mining = /^(Large|Medium|Small)MiningHardpoint(\d+)$/.exec(slot)
  if (mining) return `Minage ${HARDPOINT_SIZES[mining[1]]} ${mining[2]}`
  const reserved = /^([A-Za-z]+?)(\d+)$/.exec(slot)
  if (reserved && RESERVED_SLOTS[reserved[1]]) return `${RESERVED_SLOTS[reserved[1]]} ${Number(reserved[2])}${upTo}`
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

// Noms français des types de module relevés dans le jeu, « Blindage » mis à part ; un type jamais vu en jeu garde son nom anglais.
const MODULE_TYPES: Record<string, string> = {
  'Armour': 'Blindage',
  'Auto Field-Maintenance Unit': 'Unité MAE',
  'Chaff Launcher': 'Paillettes',
  'Collector Limpet Controller': 'Collecteur',
  'Fragment Cannon': 'Canon à frag.',
  'Frame Shift Drive': 'FSD',
  'Fuel Scoop': 'Récupérateur de carburant',
  'Heat Sink Launcher': 'Dissipateur thermique',
  'Hull Reinforcement Package': 'Renforcement de coque',
  'Kill Warrant Scanner': 'Détecteur ADR',
  'Life Support': 'Systèmes de survie',
  'Multi-cannon': 'Multi-canon',
  'Point Defence': 'Tourelle de défense ponctuelle',
  'Power Distributor': 'Répartiteur de puissance',
  'Power Plant': 'Générateur',
  'Prospector Limpet Controller': 'Prospecteur',
  'Pulse Laser': 'Laser à impuls.',
  'Refinery': 'Raffinerie',
  'Sensors': 'Capteurs',
  'Shield Booster': 'Survolteur de bouclier',
  'Shield Cell Bank': 'Réserve de cellules d\'énergie',
  'Shield Generator': 'Générateur de bouclier',
  'Surface Scanner': 'Détecteur de surface',
  'Thrusters': 'Propulseurs',
  'Wake Scanner': 'Détecteur sillage',
}

export const moduleTypeLabel = (target: string): string => MODULE_TYPES[target] ?? target

// « Propulseurs : Dirty Drive Tuning » ; l'effet expérimental seul quand la ligne n'a pas de plan.
export const lineLabel = (line: WishlistLine): string => `${moduleTypeLabel(line.target)} : ${line.blueprint ?? line.experimental}`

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
export const CRAFT_TARGETS: Record<string, string> = { Suit: 'Combinaison', Weapon: 'Arme', Guardian: 'Gardiens', Human: 'Humain' }

export function craftGradeLabel(craft: CraftKey): string {
  if (craft.grade === null) return ''
  return craft.kind === 'SYNTHESIS' ? SYNTHESIS_GRADES[craft.grade - 1] : `G${craft.grade}`
}

// Titre sous lequel une recette est rangée : la combinaison ou l'arme améliorée, sinon ce que vise la recette.
export function craftGroup(craft: CraftKey): string {
  return craft.kind === 'SUIT_WEAPON_UPGRADE' ? craft.name : CRAFT_TARGETS[craft.target] ?? craft.target
}

// Nom d'une recette sous son titre ; une synthèse sans bonus s'appelle « None » dans les données.
export function craftName(craft: CraftKey): string {
  if (craft.kind === 'SUIT_WEAPON_UPGRADE') return `Passer au grade ${craft.grade}`
  return craft.name === 'None' ? 'Sans bonus' : craft.name
}

import type { EngineerStanding, FleetModule, LineEngineer } from '../types/engineering.types'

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

const HARDPOINT_SIZES: Record<string, string> = { Huge: 'énorme', Large: 'grande', Medium: 'moyenne', Small: 'petite' }

// Emplacement du journal (Loadout.Modules[].Slot) en français : « Slot03_Size5 » → « Optionnel 3 (taille 5) ».
export function slotLabel(slot: string): string {
  if (SLOTS[slot]) return SLOTS[slot]
  const hardpoint = /^(Huge|Large|Medium|Small)Hardpoint(\d+)$/.exec(slot)
  if (hardpoint) return `Arme ${HARDPOINT_SIZES[hardpoint[1]]} ${hardpoint[2]}`
  const utility = /^TinyHardpoint(\d+)$/.exec(slot)
  if (utility) return `Utilitaire ${utility[1]}`
  const optional = /^Slot(\d+)_Size(\d+)$/.exec(slot)
  if (optional) return `Optionnel ${Number(optional[1])} (taille ${optional[2]})`
  const military = /^Military(\d+)$/.exec(slot)
  if (military) return `Militaire ${Number(military[1])}`
  return slot
}

// Groupes d'affichage, dans l'ordre du panneau d'équipement du jeu ; les modules sans catégorie (cosmétiques) n'y sont pas.
export const MODULE_GROUPS = [
  { category: 'hardpoint', label: 'Armes', icon: 'mdi-crosshairs' },
  { category: 'utility', label: 'Utilitaires', icon: 'mdi-shield-outline' },
  { category: 'standard', label: 'Modules principaux', icon: 'mdi-engine-outline' },
  { category: 'internal', label: 'Modules optionnels', icon: 'mdi-puzzle-outline' },
]

export function moduleLabel(module: FleetModule): string {
  const size = module.class !== null && module.rating ? ` ${module.class}${module.rating}` : ''
  return `${module.name ?? module.item}${size}`
}

// Où en est le commandant avec un ingénieur : « Débloqué, rang 5 », « Invité »… ; « Inconnu » s'il ne l'a jamais croisé.
export function standingLabel(standing: EngineerStanding | undefined): string {
  if (!standing) return 'Inconnu'
  if (standing.progress === 'Unlocked' && standing.rank !== null) return `Débloqué, rang ${standing.rank}`
  return progressLabel(standing.progress)
}

function progressLabel(progress: string): string {
  switch (progress) {
    case 'Unlocked': return 'Débloqué'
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
  if (engineer.progress === 'Unlocked') return `${engineer.name} · rang ${engineer.rank ?? 0} sur ${topGrade}`
  return `${engineer.name} · ${engineer.progress === null ? 'inconnu' : progressLabel(engineer.progress).toLowerCase()}`
}

// Familles de matériaux, dans l'ordre de l'inventaire du jeu.
export const MATERIAL_FAMILIES = [
  { family: 'RAW_MATERIAL', label: 'Bruts', icon: 'mdi-diamond-stone' },
  { family: 'MANUFACTURED_MATERIAL', label: 'Fabriqués', icon: 'mdi-cog' },
  { family: 'ENCODED_MATERIAL', label: 'Encodés', icon: 'mdi-database' },
]

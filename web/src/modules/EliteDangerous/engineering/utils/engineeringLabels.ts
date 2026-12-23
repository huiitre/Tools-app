import type { EngineerStanding, FleetModule } from '../types/engineering.types'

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
  { category: 'hardpoint', label: 'Armes' },
  { category: 'utility', label: 'Utilitaires' },
  { category: 'standard', label: 'Modules principaux' },
  { category: 'internal', label: 'Modules optionnels' },
]

export function moduleLabel(module: FleetModule): string {
  const size = module.class !== null && module.rating ? ` ${module.class}${module.rating}` : ''
  return `${module.name ?? module.item}${size}`
}

// Où en est le commandant avec un ingénieur : « Débloqué, rang 5 », « Invité »… ; « Inconnu » s'il ne l'a jamais croisé.
export function standingLabel(standing: EngineerStanding | undefined): string {
  if (!standing) return 'Inconnu'
  switch (standing.progress) {
    case 'Unlocked': return standing.rank !== null ? `Débloqué, rang ${standing.rank}` : 'Débloqué'
    case 'Invited': return 'Invité'
    case 'Acquainted': return 'Rencontré'
    case 'Known': return 'Connu'
    case 'Barred': return 'Banni'
    default: return standing.progress
  }
}

import type { ControlledState, OriginCheck, PowerplayObjective, PowerplaySystem, StationService } from '../types/powerplay.types'

// Noms des Puissances tels que le jeu les écrit.
export const POWERS = [
  'A. Lavigny-Duval', 'Aisling Duval', 'Archon Delaine', 'Denton Patreus', 'Edmund Mahon', 'Felicia Winters',
  'Jerome Archer', 'Li Yong-Rui', 'Nakato Kaine', 'Pranav Antal', 'Yuri Grom', 'Zemina Torval',
]

export const OBJECTIVES: Array<{ code: PowerplayObjective; label: string; hint: string }> = [
  { code: 'REINFORCEMENT', label: 'Renforcement', hint: 'Systèmes de ta Puissance' },
  { code: 'ACQUISITION', label: 'Acquisition', hint: 'Systèmes inoccupés que ta Puissance peut gagner' },
  { code: 'UNDERMINING', label: 'Sape', hint: 'Systèmes des autres Puissances' },
]

export const CONTROLLED_STATES: Array<{ code: ControlledState; label: string; english: string }> = [
  { code: 'Exploited', label: 'Exploité', english: 'Exploited' },
  { code: 'Fortified', label: 'Consolidé', english: 'Fortified' },
  { code: 'Stronghold', label: 'Défendu', english: 'Stronghold' },
]

export function stateLabel(state: PowerplaySystem['state']): string {
  if (state === null) return 'Sans Powerplay'
  return CONTROLLED_STATES.find(item => item.code === state)?.label ?? 'Inoccupé'
}

// Le jeu donne parfois une progression aberrante (12 271 au lieu de 0 à 1 environ) : elle n'est pas affichée.
const MAX_PLAUSIBLE_PROGRESS = 10

export function progressLabel(progress: number | null | undefined): string | null {
  if (progress === null || progress === undefined || progress > MAX_PLAUSIBLE_PROGRESS) return null
  return `${(progress * 100).toLocaleString('fr-FR', { maximumFractionDigits: 1 })} %`
}

const SERVICES: Record<StationService, string> = {
  Market: 'un marché',
  PowerContact: 'un contact de Puissance',
  Cartographics: 'la Cartographie universelle',
  VistaGenomics: 'Vista Genomics',
  SearchRescue: '«\u00a0Recherche et sauvetage\u00a0»',
}

// Pourquoi le système de départ n'est pas proposé.
export function originRefusal(check: OriginCheck, service: StationService | null): string {
  switch (check.verdict) {
    case 'Unknown': return 'aucun relevé Powerplay pour ce système'
    case 'OtherObjective': return 'ce n\'est pas le bon type de système pour cet objectif'
    case 'OtherState': return 'son état ne fait pas partie de ceux choisis'
    case 'Anarchy': return 'système en anarchie, la tâche y est impossible'
    case 'Fighting': return `${check.stationName} appartient à une faction en guerre, et aucune autre station n'y a ${service ? SERVICES[service] : 'le service'}`
    default: return `aucune station connue n'y a ${service ? SERVICES[service] : 'le service'}`
  }
}

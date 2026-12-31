import type { GalaxyPosition } from '@/modules/EliteDangerous/search/types/search.types'

export type PowerplayObjective = 'ACQUISITION' | 'REINFORCEMENT' | 'UNDERMINING'

// États d'un système contrôlé, tels que le jeu les écrit.
export type ControlledState = 'Exploited' | 'Fortified' | 'Stronghold'

// Services de station que Tools enregistre.
export type StationService = 'Market' | 'PowerContact' | 'Cartographics' | 'VistaGenomics' | 'SearchRescue'

export interface PowerplaySystem {
  systemAddress: number
  name: string
  x: number
  y: number
  z: number
  // null : le système n'a plus de Powerplay.
  state: ControlledState | 'Unoccupied' | null
  controllingPower: string | null
  powers: string[]
  // Progression dans l'état actuel, 0,24 = 24 %.
  controlProgress: number | null
  // Points du cycle en cours.
  reinforcement: number | null
  undermining: number | null
  // Système inoccupé : progression de chaque Puissance.
  conflictProgress: Record<string, number>
  // null : pas encore relevé.
  anarchy: boolean | null
  observedAt: string
}

export type OriginVerdict = 'Suitable' | 'Unknown' | 'OtherObjective' | 'OtherState' | 'Anarchy' | 'NoService' | 'Fighting'

// Le système de départ convient-il, sinon pourquoi.
export interface OriginCheck {
  systemName: string | null
  verdict: OriginVerdict
  // Base où l'on se bat.
  stationName: string | null
}

export interface PowerplaySearchResult {
  origin: GalaxyPosition
  // null : système imposé, le départ ne compte pas.
  originCheck: OriginCheck | null
  systems: PowerplaySystem[]
}

export interface PowerplaySearchRequest {
  power: string
  objective: PowerplayObjective
  states: ControlledState[]
  // Service exigé dans une station du système.
  service: StationService | null
  // Cette station n'est pas une base au sol.
  inSpace: boolean
  avoidAnarchy: boolean
  // Système imposé par la mission, rendu seul ; vide : les plus proches.
  system: string
  // Nom du système de départ, ignoré si la position est donnée.
  origin: string
  position: GalaxyPosition | null
}

// Station où se rendre dans un système.
export interface StationPlace {
  marketId: number
  stationName: string
  systemAddress: number
  // Base au sol, sur l'astre bodyName ; null : astre inconnu.
  onGround: boolean
  bodyName: string | null
  distanceLs: number | null
  // null : plateformes inconnues.
  largePads: number | null
}

// Marchandise qu'une station vend au joueur (prix d'achat et stock) ou lui achète (prix de vente et demande).
export interface StationOffer {
  marketId: number
  stationName: string
  systemAddress: number
  systemName: string
  x: number
  y: number
  z: number
  // Base au sol, sur l'astre bodyName ; null : astre inconnu.
  onGround: boolean
  bodyName: string | null
  distanceLs: number | null
  // null : plateformes inconnues.
  largePads: number | null
  symbol: string
  name: string
  nameFr: string | null
  price: number
  quantity: number
  observedAt: string
}

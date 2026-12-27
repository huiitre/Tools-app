import type { Stock, StockLine } from '@/modules/EliteDangerous/shared/types/stock.types'
import type { CommanderShip, FleetShip, SoldShip } from '@/modules/EliteDangerous/ship/types/ship.types'

// Échelles de rang de l'événement Rank, dans l'ordre d'affichage.
export type RankKind = 'Explore' | 'Exobiologist' | 'Combat' | 'Trade' | 'Soldier' | 'CQC' | 'Federation' | 'Empire'

export interface CommanderRank {
  kind: RankKind
  // Rang atteint (0 = premier rang de l'échelle).
  rank: number
  // Progression vers le rang suivant, en %, null tant que le jeu ne l'a pas donnée.
  progress: number | null
}

// Open, Solo ou Group (groupe privé), tel que LoadGame l'écrit.
export type GameMode = 'Open' | 'Solo' | 'Group'

export interface CommanderState {
  // Identifiant Frontier : un même compte Tools peut jouer plusieurs commandants.
  fid: string
  name: string
  // Solde en crédits, null avant le chargement de la partie.
  credits: number | null
  gameMode: GameMode | null
  // Nom du groupe privé, en mode Group seulement.
  group: string | null
  ranks: CommanderRank[]
  // Horodatage du chargement de la partie : un Status.json plus ancien appartient à la session précédente.
  sessionStartedAt: string
}

// --- Inventaire et ingénieurs ---

// Casier à pied.
export interface ShipLockerStock {
  items: StockLine[]
  components: StockLine[]
  consumables: StockLine[]
  data: StockLine[]
  at: string
}

// progress : Known, Invited, Acquainted, Unlocked ou Barred.
export interface EngineerStanding {
  engineerId: number
  name: string
  progress: string
  rank: number | null
  rankProgress: number | null
}

// Où en est un commandant avec chaque ingénieur.
export interface CommanderEngineers {
  commanderFid: string
  engineers: EngineerStanding[]
  at: string
}

// --- Échanges avec l'API ---

// Ce que le journal vient de changer : un relevé absent ne change rien.
export interface CommanderObservation {
  materials: Stock | null
  shipLocker: ShipLockerStock | null
  cargo: Stock | null
  engineers: EngineerStandings | null
  ships: CommanderShip[]
  soldShips: SoldShip[]
}

export interface EngineerStandings {
  engineers: EngineerStanding[]
  at: string
}

// Commandant tel que l'API le connaît, même sans le jeu.
export interface CommanderProfile {
  commanderFid: string
  commanderName: string
  engineers: EngineerStandings | null
  ships: FleetShip[]
}

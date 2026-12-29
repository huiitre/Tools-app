// Vaisseau piloté, d'après le dernier Loadout.
export interface ShipInfo {
  // Numéro du vaisseau dans la flotte du commandant.
  id: number
  // Nom du modèle (« Mandalay »).
  type: string
  // Nom et immatriculation donnés par le commandant, null s'il n'en a pas mis.
  name: string | null
  ident: string | null
  // Coût du rachat en cas de destruction.
  rebuy: number
  // Portée de saut à vide, réservoir plein.
  maxJumpRangeLy: number
}

// Carburant du vaisseau, en tonnes.
export interface FuelLevel {
  main: number
  // Petit réservoir qui alimente le réacteur.
  reservoir: number
  // Capacité du réservoir principal ; null tant que le jeu ne l'a pas donnée.
  capacity: number | null
}

// --- Flotte du commandant ---

export interface ModuleModifier {
  label: string
  value: number
  originalValue: number
  lessIsGood: boolean
}

export interface ModuleEngineering {
  blueprintId: number | null
  blueprintName: string
  level: number
  quality: number
  engineer: string | null
  engineerId: number | null
  experimentalEffect: string | null
  modifiers: ModuleModifier[]
}

export interface ShipModule {
  slot: string
  item: string
  engineering: ModuleEngineering | null
}

// modules null : vaisseau seulement vu au hangar.
export interface CommanderShip {
  shipId: number
  type: string
  name: string | null
  ident: string | null
  modules: ShipModule[] | null
  at: string
}

export interface SoldShip {
  shipId: number
  at: string
}

// category : hardpoint, utility, standard, internal ; target null : module sans plan.
// blueprint, experimental : noms des recettes de l'amélioration actuelle, null si inconnue.
export interface FleetModule {
  slot: string
  item: string
  name: string | null
  nameFr: string | null
  category: string | null
  class: number | null
  rating: string | null
  mount: string | null
  target: string | null
  engineering: ModuleEngineering | null
  blueprint: string | null
  experimental: string | null
}

export interface FleetShip {
  shipId: number
  type: string
  name: string | null
  ident: string | null
  at: string
  modules: FleetModule[] | null
}

export interface CommanderFleet {
  commanderFid: string
  ships: FleetShip[]
}

// Module en réserve. storageSlot null : rangé depuis le dernier relevé du jeu, qui ne donne pas encore son numéro.
// system null : en cours de transfert.
export interface StoredModule {
  item: string
  storageSlot: number | null
  marketId: number | null
  system: string | null
}

// Réserve complète, avec la station où elle a été relevée.
export interface ModuleStorage {
  marketId: number
  system: string
  modules: StoredModule[]
}

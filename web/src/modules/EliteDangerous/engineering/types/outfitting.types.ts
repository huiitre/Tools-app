import type { ModuleModifier } from '@/modules/EliteDangerous/ship/types/ship.types'

// Vaisseau du jeu. known faux : trop récent, ses caractéristiques ne sont pas encore publiées.
export interface ShipOffer {
  symbol: string
  name: string
  manufacturer: string | null
  price: number | null
  known: boolean
}

// modifiers : valeurs relevées dans le journal sur un module déjà amélioré ; null pour une amélioration à faire.
export interface BuildEngineering {
  blueprint: string | null
  grade: number
  experimental: string | null
  modifiers: ModuleModifier[] | null
}

export interface BuildModule {
  slot: string
  module: string
  engineering: BuildEngineering | null
}

// sourceShipId : vaisseau possédé dont le projet est la copie, null s'il part d'un vaisseau neuf.
export interface ShipBuild {
  id: number
  commanderFid: string
  name: string
  ship: string
  sourceShipId: number | null
  modules: BuildModule[]
  createdAt: string
  updatedAt: string
}

export interface NewShipBuild {
  commanderFid: string
  name: string
  ship: string
  sourceShipId: number | null
  modules: BuildModule[]
}

// key : identifie le module dans un projet ; target null : module sans plan d'ingénieur.
export interface FittedModule {
  key: string
  item: string
  name: string
  nameFr: string | null
  class: number
  rating: string
  mount: string | null
  preEngineered: boolean
  target: string | null
  price: number
  mass: number
  power: number
  engineering: BuildEngineering | null
}

// Station où acheter. modules : symboles qu'elle vend parmi ceux cherchés, vaisseau compris ; readAt : date du relevé de son équipement.
export interface ModuleSeller {
  station: string
  system: string
  systemId: number
  needsPermit: boolean
  distance: number
  distanceToArrival: number
  // Plus grande plateforme : L, M ou S, vide si inconnue.
  pad: string
  readAt: string | null
  modules: string[]
}

// ambiguous : modules dont on ne sait pas si la version ordinaire est vendue, ou seulement la préconçue.
export interface ModuleSellers {
  stations: ModuleSeller[]
  ambiguous: string[]
}

export interface BuildSlot {
  slot: string
  category: string
  size: number
  module: FittedModule | null
}

export interface ByDamageType {
  kinetic: number
  thermal: number
  explosive: number
}

export interface WeaponLine {
  slot: string
  damage: number
  sustainedDamage: number
  piercing: number
  range: number
  falloff: number
  energy: number
  heat: number
}

export interface ShipStatistics {
  price: number
  mass: { hull: number; unladen: number; laden: number; fuel: number; reserveFuel: number; cargo: number; passengers: number }
  jump: { max: number; fullTank: number; laden: number; rangeUnladen: number; rangeLaden: number }
  motion: { speed: number; boost: number | null; pitch: number; roll: number; yaw: number }
  power: { available: number; retracted: number; deployed: number }
  shield: { strength: number; resistances: ByDamageType; effective: ByDamageType; cells: number; recover: number | null; recharge: number | null }
  hull: {
    armour: number
    hardness: number
    resistances: ByDamageType
    causticResistance: number
    effective: ByDamageType
    moduleArmour: number
    moduleProtection: number
  }
  weapons: {
    damage: number
    sustainedDamage: number
    sustainedByType: { absolute: number; explosive: number; kinetic: number; thermal: number }
    energy: number
    heat: number
    capacitorSeconds: number | null
    lines: WeaponLine[]
  }
}

export interface BuildSheet {
  ship: string
  slots: BuildSlot[]
  statistics: ShipStatistics
  problems: string[]
}

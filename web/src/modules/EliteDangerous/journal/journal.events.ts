import type { JournalEvent } from './journal.types'

// Format des événements du journal et des fichiers d'état, tel que le jeu les écrit : seul endroit où il est décrit.
// Seuls les champs lus par Tools y figurent ; un champ absent des anciens journaux est facultatif.

// --- Partie et commandant ---

export interface FileheaderEvent extends JournalEvent {
  Odyssey?: boolean
}

export interface CommanderEvent extends JournalEvent {
  FID: string
  Name: string
}

export interface LoadGameEvent extends JournalEvent {
  FID: string
  Commander: string
  Odyssey?: boolean
  GameMode?: 'Open' | 'Solo' | 'Group'
  // Nom du groupe privé, en mode Group seulement.
  Group?: string
  Credits: number
}

// Rank, Progress et Promotion ont un champ numérique par échelle concernée (Combat, Explore…), lus un par un.

export interface LoadoutEvent extends JournalEvent {
  // Symbole du modèle, en minuscules (« mandalay »).
  Ship: string
  ShipName?: string
  ShipIdent?: string
  Rebuy: number
  MaxJumpRange: number
  FuelCapacity: { Main: number; Reserve: number }
}

// --- Déplacements ---

// Location, FSDJump et CarrierJump.
export interface SystemArrivalEvent extends JournalEvent {
  StarSystem: string
  SystemAddress: number
  StarPos: number[]
  Population?: number
}

// ApproachBody, et Location quand le commandant est près d'une planète (BodyType « Planet »).
export interface BodyEvent extends JournalEvent {
  Body: string
  BodyID: number
}

// Docked, et Location quand le vaisseau est amarré (Docked vaut true).
export interface StationEvent extends JournalEvent {
  StationName: string
  StationName_Localised?: string
  StationType: string
  MarketID: number
  StationServices?: string[]
}

export interface FsdTargetEvent extends JournalEvent {
  Name: string
  SystemAddress: number
  StarClass: string
  RemainingJumpsInRoute?: number
}

export interface StartJumpEvent extends JournalEvent {
  // « Hyperspace » ou « Supercruise ».
  JumpType: string
  // Présents pour un saut vers un autre système.
  StarSystem?: string
  SystemAddress?: number
  StarClass?: string
}

// --- Exploration ---

// Part d'un gaz de l'atmosphère ou d'un matériau de surface, en %.
export interface NamedShare {
  Name: string
  Percent: number
}

export interface ScanEvent extends JournalEvent {
  StarSystem?: string
  SystemAddress: number
  BodyName: string
  BodyID: number
  ScanType: string
  DistanceFromArrivalLS: number
  // L'un ou l'autre ; aucun des deux pour une ceinture d'astéroïdes.
  StarType?: string
  PlanetClass?: string
  StellarMass?: number
  MassEM?: number
  Landable?: boolean
  TerraformState?: string
  WasDiscovered: boolean
  WasMapped: boolean
  WasFootfalled?: boolean
  // [{ "Star": 2 }, { "Null": 0 }] : du plus proche au plus lointain.
  Parents?: Array<Record<string, number>>
  Luminosity?: string
  AtmosphereType?: string
  Atmosphere?: string
  AtmosphereComposition?: NamedShare[]
  SurfaceGravity?: number
  SurfaceTemperature?: number
  SurfacePressure?: number
  Volcanism?: string
  Materials?: NamedShare[]
  OrbitalPeriod?: number
}

export interface FssDiscoveryScanEvent extends JournalEvent {
  SystemAddress: number
  SystemName?: string
  BodyCount?: number
}

export interface FssAllBodiesFoundEvent extends JournalEvent {
  SystemAddress: number
  SystemName?: string
  Count?: number
}

// FSSBodySignals et SAASignalsFound (les genres, seulement après le DSS).
export interface BodySignalsEvent extends JournalEvent {
  BodyName: string
  BodyID: number
  SystemAddress: number
  Signals: Array<{ Type: string; Count: number }>
  Genuses?: Array<{ Genus: string; Genus_Localised?: string }>
}

export interface SaaScanCompleteEvent extends JournalEvent {
  SystemAddress?: number
  BodyID: number
  BodyName: string
  ProbesUsed: number
  EfficiencyTarget: number
}

export interface SellExplorationDataEvent extends JournalEvent {
  Systems: string[]
}

export interface MultiSellExplorationDataEvent extends JournalEvent {
  Discovered: { SystemName: string }[]
}

// --- Exobiologie ---

export interface ScanOrganicEvent extends JournalEvent {
  ScanType: 'Log' | 'Sample' | 'Analyse'
  Genus: string
  Species: string
  Species_Localised?: string
  Variant: string
  Variant_Localised?: string
  SystemAddress: number
  Body: number
  WasLogged?: boolean
}

export interface SellOrganicDataEvent extends JournalEvent {
  MarketID: number
  BioData: {
    Genus: string
    Species: string
    Species_Localised?: string
    Variant: string
    Variant_Localised?: string
    Value: number
    Bonus: number
  }[]
}

// --- Fichiers d'état ---

// Status.json : chaque champ n'est présent que dans la situation qui le concerne.
export interface StatusFile extends JournalEvent {
  Flags?: number
  GuiFocus?: number
  // Solde du commandant.
  Balance?: number
  // Absent hors du vaisseau (à pied, en SRV).
  Fuel?: { FuelMain: number; FuelReservoir: number }
  // Près d'une planète ou à sa surface.
  Latitude?: number
  Longitude?: number
  Heading?: number
  BodyName?: string
  PlanetRadius?: number
}

// NavRoute.json : la route tracée, du système de départ à la destination.
export interface NavRouteFile extends JournalEvent {
  Route?: Array<{ StarSystem: string; SystemAddress: number; StarClass: string; StarPos: number[] }>
}

// Système habité : le jeu écrit « jamais découvert » sur un balisage de navigation ou un astre déjà cartographié, à ignorer.
export function trustedWasDiscovered(scan: ScanEvent): boolean | null {
  if (scan.WasDiscovered === false && (scan.ScanType === 'NavBeaconDetail' || scan.WasMapped)) return null
  return scan.WasDiscovered ?? null
}

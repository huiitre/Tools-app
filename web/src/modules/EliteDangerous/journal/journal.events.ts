import type { JournalEvent } from './journal.types'

// Format des événements du journal et des fichiers d'état, tel que le jeu les écrit : seul endroit où il est décrit.
// Seuls les champs lus par Tools y figurent ; un champ absent des anciens journaux est facultatif.

// --- Partie et commandant ---

export interface FileheaderEvent extends JournalEvent {
  // « French/FR », « English/UK »…
  language?: string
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
  ShipID: number
  // Symbole du modèle, en minuscules (« mandalay »).
  Ship: string
  ShipName?: string
  ShipIdent?: string
  Rebuy: number
  MaxJumpRange: number
  FuelCapacity: { Main: number; Reserve: number }
  CargoCapacity: number
  Modules?: LoadoutModule[]
}

export interface LoadoutModule {
  Slot: string
  Item: string
  Engineering?: {
    Engineer?: string
    EngineerID?: number
    BlueprintID?: number
    BlueprintName: string
    Level: number
    Quality: number
    ExperimentalEffect?: string
    // ValueStr à la place de Value pour un réglage non chiffré.
    Modifiers?: Array<{ Label: string; Value?: number; OriginalValue?: number; LessIsGood?: number }>
  }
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

// Embark et Disembark. Taxi : navette ; Multicrew : vaisseau d'un autre joueur. Station absente sur une planète.
export interface BoardingEvent extends JournalEvent {
  Taxi?: boolean
  Multicrew?: boolean
  StationName?: string
  StationType?: string
  MarketID?: number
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

// --- Fleet carrier ---

// CarrierType : « FleetCarrier » (personnel) ou « SquadronCarrier » ; absent des anciens journaux et de quelques événements.
export interface CarrierEvent extends JournalEvent {
  CarrierID: number
  CarrierType?: string
}

export interface CarrierStatsEvent extends CarrierEvent {
  Callsign: string
  Name: string
  DockingAccess?: string
  FuelLevel: number
  PendingDecommission: boolean
  SpaceUsage: { TotalCapacity: number; Cargo: number; CargoSpaceReserved: number; FreeSpace: number }
  Finance: { CarrierBalance: number; AvailableBalance: number }
  // Enabled absent d'un service non installé.
  Crew: Array<{ CrewRole: string; Activated: boolean; Enabled?: boolean }>
}

export interface CarrierFinanceEvent extends CarrierEvent {
  CarrierBalance: number
  AvailableBalance: number
}

export interface CarrierBankTransferEvent extends CarrierEvent {
  Deposit?: number
  Withdraw?: number
  CarrierBalance: number
}

export interface CarrierDepositFuelEvent extends CarrierEvent {
  Total: number
}

// Entre la soute du vaisseau et celle du carrier ou d'un véhicule. Type : symbole de la marchandise (« tritium »).
export interface CargoTransferEvent extends JournalEvent {
  Transfers: Array<{ Type: string; Count: number; Direction: string }>
}

// MarketBuy et MarketSell.
export interface MarketTradeEvent extends JournalEvent {
  MarketID: number
  Type: string
  Count: number
}

export interface CarrierNameChangedEvent extends CarrierEvent {
  Callsign: string
  Name: string
}

// Écrit à l'arrivée du carrier, même loin du commandant, et à chaque chargement de partie.
export interface CarrierLocationEvent extends CarrierEvent {
  StarSystem: string
  SystemAddress: number
}

// CarrierJump, quand le commandant est à bord : écrit une fois le carrier arrivé. MarketID = CarrierID.
export interface CarrierArrivalEvent extends SystemArrivalEvent {
  MarketID?: number
}

export interface CarrierJumpRequestEvent extends CarrierEvent {
  SystemName: string
  SystemAddress: number
  Body?: string
  DepartureTime?: string
}

// --- Vaisseaux rangés ---

export interface StoredShipsEvent extends JournalEvent {
  MarketID: number
  ShipsHere: Array<{ ShipID: number; ShipType: string; Name?: string; Value?: number }>
  // InTransit : en cours de transfert, sans ShipMarketID.
  ShipsRemote: Array<{ ShipID: number; ShipType: string; Name?: string; Value?: number; ShipMarketID?: number; InTransit?: boolean }>
}

export interface ShipyardTransferEvent extends JournalEvent {
  ShipID: number
  ShipType: string
  // Destination, là où est le commandant.
  MarketID: number
}

export interface ShipyardSwapEvent extends JournalEvent {
  ShipID: number
  StoreShipID?: number
  StoreOldShip?: string
  MarketID: number
}

// --- Ingénierie ---

// Symbole en minuscules (« carbon ») et quantité.
export interface NamedCount {
  Name: string
  Count: number
}

export interface MaterialsEvent extends JournalEvent {
  Raw?: NamedCount[]
  Manufactured?: NamedCount[]
  Encoded?: NamedCount[]
}

// MaterialCollected, MaterialDiscarded, ScientificResearch.
export interface MaterialChangeEvent extends JournalEvent {
  Name: string
  Count: number
}

export interface MaterialTradeEvent extends JournalEvent {
  Paid: { Material: string; Quantity: number }
  Received: { Material: string; Quantity: number }
}

// EngineerCraft (Ingredients), Synthesis et TechnologyBroker (Materials), MissionCompleted (MaterialsReward).
export interface MaterialListEvent extends JournalEvent {
  Ingredients?: NamedCount[]
  Materials?: NamedCount[]
  MaterialsReward?: NamedCount[]
}

export interface EngineerContributionEvent extends JournalEvent {
  Type: string
  Material?: string
  Quantity: number
}

export interface EngineerProgressEntry {
  Engineer: string
  EngineerID: number
  Progress: string
  Rank?: number
  RankProgress?: number
}

// Liste complète au chargement de la partie ; un seul ingénieur, à plat, quand il change.
export interface EngineerProgressEvent extends JournalEvent, Partial<EngineerProgressEntry> {
  Engineers?: EngineerProgressEntry[]
}

export interface CargoEvent extends JournalEvent {
  Vessel: string
  // Tonnes à bord.
  Count: number
  // Souvent absent du journal ; toujours présent dans Cargo.json, qui a la même forme.
  Inventory?: NamedCount[]
}

// Contenu souvent absent du journal ; toujours présent dans ShipLocker.json, qui a la même forme.
export interface ShipLockerEvent extends JournalEvent {
  Items?: NamedCount[]
  Components?: NamedCount[]
  Consumables?: NamedCount[]
  Data?: NamedCount[]
}

// ShipyardSell et ShipyardBuy (SellShipID), SellShipOnRebuy (SellShipId).
export interface ShipSoldEvent extends JournalEvent {
  SellShipID?: number
  SellShipId?: number
}

// --- Modules entreposés ---

// Toute la réserve du commandant, écrite à l'ouverture de l'équipement d'une station.
export interface StoredModulesEvent extends JournalEvent {
  MarketID: number
  StarSystem: string
  // InTransit : en cours de transfert, sans StarSystem ni MarketID.
  Items: Array<{ Name: string; StorageSlot: number; StarSystem?: string; MarketID?: number; InTransit?: boolean }>
}

// ModuleBuy : StoredItem, l'ancien module s'il part en réserve. ModuleBuyAndStore : BuyItem y va directement.
export interface ModuleBuyEvent extends JournalEvent {
  MarketID: number
  BuyItem: string
  StoredItem?: string
}

export interface ModuleStoreEvent extends JournalEvent {
  MarketID: number
  StoredItem: string
}

export interface MassModuleStoreEvent extends JournalEvent {
  MarketID: number
  Items: Array<{ Name: string }>
}

// SwapOutItem : module du vaisseau qui prend sa place en réserve.
export interface ModuleRetrieveEvent extends JournalEvent {
  MarketID: number
  RetrievedItem: string
  SwapOutItem?: string
}

// StorageSlot : sa place dans la réserve.
export interface ModuleSellRemoteEvent extends JournalEvent {
  StorageSlot: number
  SellItem: string
}

export interface FetchRemoteModuleEvent extends JournalEvent {
  StorageSlot: number
  StoredItem: string
}

// --- Missions ---

// MissionCompleted, MissionFailed et MissionAbandoned ; les autres événements de mission en ajoutent.
export interface MissionEvent extends JournalEvent {
  MissionID: number
  Name: string
}

// Les champs facultatifs dépendent du type de mission.
export interface MissionAcceptedEvent extends MissionEvent {
  LocalisedName?: string
  Faction: string
  DestinationSystem?: string
  DestinationStation?: string
  DestinationSettlement?: string
  Expiry?: string
  Reward?: number
  TargetFaction?: string
  KillCount?: number
  Commodity?: string
  Commodity_Localised?: string
  Count?: number
  // Mission d'escadrille.
  Wing?: boolean
}

export interface MissionRedirectedEvent extends MissionEvent {
  NewDestinationSystem?: string
  NewDestinationStation?: string
}

// Dépôt de la marchandise d'une mission d'escadrille ; quantités de toute l'escadrille.
export interface CargoDepotEvent extends JournalEvent {
  MissionID: number
  ItemsDelivered: number
}

export interface ListedMission {
  MissionID: number
  Name: string
  // Secondes restantes.
  Expires: number
}

// À chaque connexion : les missions du commandant, sans leur détail.
export interface MissionsEvent extends JournalEvent {
  Active: ListedMission[]
  Complete: ListedMission[]
}

// Bounty et FactionKillBond : une cible abattue.
export interface KillRewardEvent extends JournalEvent {
  VictimFaction?: string
}

// Vaisseau ciblé : pilote et faction ne viennent qu'au fil du scan.
export interface ShipTargetedEvent extends JournalEvent {
  PilotName_Localised?: string
  Faction?: string
}

// Victim : nom du pilote, sans sa faction.
export interface CommitCrimeEvent extends JournalEvent {
  CrimeType: string
  Victim?: string
}

// --- Powerplay ---

// Powerplay (écrit au chargement si le commandant a une Puissance) et PowerplayJoin.
export interface PowerplayEvent extends JournalEvent {
  Power: string
}

export interface PowerplayDefectEvent extends JournalEvent {
  FromPower: string
  ToPower: string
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

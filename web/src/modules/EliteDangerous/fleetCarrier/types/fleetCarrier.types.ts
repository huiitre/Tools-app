// Relevés du carrier : chacun porte sa date (at, ISO UTC), le plus récent gagne.
export interface CarrierFinance {
  balance: number
  availableBalance: number
  at: string
}

export interface CarrierFuel {
  tonnes: number
  // Diminué par Tools à un saut, faute de relevé du jeu depuis.
  estimated: boolean
  at: string
}

export interface CarrierFuelReading {
  tonnes: number
  at: string
}

export interface CarrierService {
  // Nom du journal (« VistaGenomics »).
  role: string
  installed: boolean
  // Faux = suspendu.
  enabled: boolean
}

export interface CarrierStatus {
  services: CarrierService[]
  totalCapacity: number
  freeSpace: number
  cargo: number
  // Part de cargo en tritium, suivie par les transferts ; null : jamais suivie.
  holdTritium: number | null
  reservedSpace: number
  dockingAccess: string | null
  pendingDecommission: boolean
  at: string
}

export interface CarrierPosition {
  systemAddress: number
  systemName: string
  // null si aucune source ne connaît le système.
  x: number | null
  y: number | null
  z: number | null
  at: string
}

export interface CarrierShip {
  shipId: number
  // Symbole du modèle (« Python_NX »).
  type: string
  name: string | null
  value: number | null
}

export interface CarrierShips {
  ships: CarrierShip[]
  at: string
}

export interface CarrierJump {
  systemAddress: number
  systemName: string
  bodyName: string | null
  departsAt: string
  cancelled: boolean
  // Arrivée vécue à bord ; null tant que le carrier n'est pas arrivé, ou si le commandant était ailleurs.
  arrivedAt: string | null
  // Moment de la demande, de l'annulation ou de l'arrivée à bord.
  at: string
}

// Ce que Tools a lu dans le journal ; null = jamais vu.
export interface CarrierObservation {
  carrierId: number
  callsign: string | null
  name: string | null
  finance: CarrierFinance | null
  fuel: CarrierFuelReading | null
  status: CarrierStatus | null
  position: CarrierPosition | null
  ships: CarrierShips | null
  jump: CarrierJump | null
}

export interface ServiceUpkeep {
  role: string
  label: string
  suspended: boolean
  weeklyCost: number
}

export interface BalanceProjection {
  weeklyUpkeep: number
  // Dernier relevé moins les prélèvements passés depuis.
  estimatedBalance: number
  weeksCovered: number
  // Les mêmes semaines en mois et années, « 1 an et 5 mois » ; null sous un mois.
  coveredDuration: string | null
  thresholdWeeks: number
  thresholdDuration: string | null
  belowThreshold: boolean
  nextChargeAt: string
  // null si le solde est déjà sous le seuil.
  thresholdReachedAt: string | null
  // Premier prélèvement que le solde ne couvre plus.
  emptyAt: string | null
}

export interface CarrierRouteStep {
  systemAddress: number
  systemName: string
  x: number
  y: number
  z: number
  distanceLy: number
  mustRestock: boolean
  restockTonnes: number
  hasIcyRing: boolean
  isPristine: boolean
  // Système demandé (départ, étape ou arrivée), et non un simple relais.
  isStop: boolean
}

// Route calculée, pas encore suivie.
export interface PlannedCarrierRoute {
  steps: CarrierRouteStep[]
  jumps: number
  distanceLy: number
  tritiumUsed: number
  // Ce que ni le réservoir ni la soute ne couvrent.
  tritiumToBuy: number
}

export interface TritiumAtStep {
  needed: number
  // Reste au réservoir en arrivant ; null si le réservoir ne suffit pas.
  remaining: number | null
  sufficient: boolean
  // À verser de la soute au réservoir avant ce saut ; 0 : rien à faire.
  fromHold: number
}

export interface CarrierRouteStepView {
  step: CarrierRouteStep
  // null : étape déjà atteinte, ou réservoir jamais relevé.
  tritium: TritiumAtStep | null
}

export interface CarrierRoute {
  // Étape où se trouve le carrier, -1 avant la route.
  currentIndex: number
  steps: CarrierRouteStepView[]
}

export interface CarrierRange {
  distanceLy: number
  // Le dernier saut peut être plus court que les 500 al de portée.
  jumps: number
}

// Distance maximale à l'instant, avec le réservoir seul, puis avec le tritium de la soute s'il y en a.
export interface CarrierRanges {
  tank: CarrierRange
  withHold: CarrierRange | null
}

// Carrier rendu par l'API : dernier état connu, coûts et prévisions calculés.
export interface FleetCarrier {
  id: number
  commanderFid: string
  carrierId: number
  callsign: string | null
  name: string | null
  finance: CarrierFinance | null
  fuel: CarrierFuel | null
  status: CarrierStatus | null
  // null tant que le réservoir ou le chargement n'a jamais été lu.
  range: CarrierRanges | null
  services: ServiceUpkeep[]
  balance: BalanceProjection | null
  position: CarrierPosition | null
  ships: CarrierShips | null
  jump: CarrierJump | null
  route: CarrierRoute | null
}

export interface FleetCarrierSettings {
  balanceAlertEnabled: boolean
  balanceThresholdMonths: number
}

// Ce que l'overlay « Système courant » montre du carrier. next null : pas d'itinéraire.
export interface CarrierOverlayState {
  jump: CarrierJump | null
  position: CarrierPosition | null
  fuel: CarrierFuel | null
  next: CarrierRouteStepView | null
  stepNumber: number | null
  stepCount: number
}

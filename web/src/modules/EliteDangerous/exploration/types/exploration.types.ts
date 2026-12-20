// Données de découverte (scans FSS, cartographie DSS) gardées à bord jusqu'à leur vente chez Universal Cartographics.

export type ScannedBodyKind = 'star' | 'planet' | 'other'

export interface ScannedBody {
  bodyId: number
  kind: ScannedBodyKind
  starType: string | null
  stellarMass: number | null
  planetClass: string | null
  terraformable: boolean
  massEm: number | null
  wasDiscovered: boolean | null
  wasMapped: boolean | null
  // Scan détaillé reçu (pas seulement une cartographie ou un nom).
  hasScan: boolean
  scanType: string
  mapped: boolean
  probesUsed: number | null
  efficiencyTarget: number | null
  // Scanné pour la première fois, ou cartographié, depuis la dernière vente du système (ou la perte du vaisseau).
  unsold: boolean
  // Sa cartographie est partie avec une vente : la refaire n'apporte rien.
  mapSold: boolean
}

export interface ScannedSystem {
  address: number
  name: string
  bodies: Map<number, ScannedBody>
  fssBodyCount: number | null
  allBodiesFound: boolean
  // Rien à vendre ici depuis la dernière vente ou la dernière mort.
  sold: boolean
  // Des données de ce système ont déjà été vendues une fois.
  soldOnce: boolean
  lost: boolean
  // Laissé de côté par une vente : le jeu ne l'achète probablement pas.
  skippedInSale: boolean
}

export interface ExplorationLedger {
  systems: Map<number, ScannedSystem>
  currentAddress: number | null
  // Client Odyssey : bonus de cartographie de 30 %.
  odyssey: boolean
}

// Scan d'un astre, tel que le journal le donne.
export interface BodyScan {
  systemAddress: number
  systemName: string
  bodyId: number
  scanType: string
  starType: string | null
  stellarMass: number | null
  planetClass: string | null
  terraformState: string | null
  massEm: number | null
  wasDiscovered: boolean | null
  wasMapped: boolean | null
}

// Cartographie d'un astre par les sondes du DSS.
export interface BodyMapping {
  systemAddress: number
  bodyId: number
  bodyName: string
  probesUsed: number
  efficiencyTarget: number
}

export interface UnsoldExploration {
  systems: number
  total: number
}

// État d'ingénierie du commandant, tel que l'API le reçoit et le rend. Dates en ISO, comme le journal.

export interface StockLine {
  symbol: string
  count: number
}

export interface MaterialStock {
  items: StockLine[]
  at: string
}

export interface ShipLockerStock {
  items: StockLine[]
  components: StockLine[]
  consumables: StockLine[]
  data: StockLine[]
  at: string
}

export interface CargoStock {
  items: StockLine[]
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

export interface EngineerStandings {
  engineers: EngineerStanding[]
  at: string
}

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

// Ce que le journal vient de changer : un relevé absent ne change rien.
export interface EngineeringObservation {
  materials: MaterialStock | null
  shipLocker: ShipLockerStock | null
  cargo: CargoStock | null
  engineers: EngineerStandings | null
  ships: CommanderShip[]
  soldShips: SoldShip[]
}

export interface CommanderEngineering {
  commanderFid: string
  commanderName: string
  materials: MaterialStock | null
  shipLocker: ShipLockerStock | null
  cargo: CargoStock | null
  engineers: EngineerStandings | null
  ships: CommanderShip[]
}

// --- Planification (page Ingénierie) ---

// nameFr : nom appris du journal, absent tant que l'objet n'a jamais été vu en jeu.
export interface BlueprintIngredient {
  symbol: string
  name: string
  nameFr: string | null
  family: string
  grade: number | null
  count: number
}

export interface BlueprintEffect {
  property: string
  value: string
  isGood: boolean
}

// grade null : expérimental.
export interface BlueprintGrade {
  grade: number | null
  ingredients: BlueprintIngredient[]
  engineers: string[]
  effects: BlueprintEffect[]
}

// target : type de module (« Frame Shift Drive »).
export interface Blueprint {
  target: string
  name: string
  experimental: boolean
  journalCodes: string[]
  grades: BlueprintGrade[]
}

// category : hardpoint, utility, standard, internal ; target null : module sans plan.
// blueprint, experimental : noms des recettes de l'amélioration actuelle, null si inconnue.
export interface FleetModule {
  slot: string
  item: string
  name: string | null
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

export interface EngineeringFleet {
  commanderFid: string
  commanderName: string
  engineers: EngineerStandings | null
  ships: FleetShip[]
}

// rolls : essais voulus pour les grades 1 à 5, 0 pour un grade non voulu.
export interface NewWishlistLine {
  commanderFid: string
  shipId: number | null
  slot: string | null
  module: string | null
  target: string
  blueprint: string | null
  rolls: number[]
  experimental: string | null
}

export interface WishlistLine extends NewWishlistLine {
  id: number
  createdAt: string
}

// Ce qui peut changer sur une ligne ; le module visé reste le même.
export interface WishlistChange {
  blueprint: string | null
  rolls: number[]
  experimental: string | null
}

// --- Liste de courses ---

// uncovered : ce qui manque encore une fois les échanges faits.
export interface ShoppingMaterial {
  symbol: string
  name: string
  nameFr: string | null
  family: string
  grade: number | null
  needed: number
  owned: number
  missing: number
  uncovered: number
}

export interface TradeSide {
  symbol: string
  name: string
  nameFr: string | null
  grade: number
  count: number
}

export interface MaterialTrade {
  family: string
  give: TradeSide
  receive: TradeSide
}

// progress null : ingénieur jamais croisé ; ready : débloqué, au rang du grade voulu.
export interface LineEngineer {
  name: string
  progress: string | null
  rank: number | null
  ready: boolean
}

// topGrade null : expérimental seul ; complete faux : une recette manque aux données, ses matériaux ne sont pas comptés.
export interface ShoppingLine {
  lineId: number
  topGrade: number | null
  complete: boolean
  engineers: LineEngineer[]
}

// stockAt null : stock jamais lu dans le journal.
export interface ShoppingList {
  commanderFid: string
  stockAt: string | null
  materials: ShoppingMaterial[]
  lines: ShoppingLine[]
  trades: MaterialTrade[]
}

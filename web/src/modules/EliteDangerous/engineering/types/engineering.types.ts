// État d'ingénierie du commandant, tel que l'API le reçoit et le rend. Dates en ISO, comme le journal.

export interface StockLine {
  symbol: string
  count: number
}

export interface MaterialStock {
  items: StockLine[]
  at: string
}

// Matériau ou marchandise du jeu ; grade null pour une marchandise.
export interface StoredItem {
  symbol: string
  name: string
  nameFr: string | null
  family: string
  grade: number | null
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

// buildId : projet d'où vient la ligne, null pour un vaisseau possédé.
export interface WishlistLine extends NewWishlistLine {
  id: number
  buildId: number | null
  createdAt: string
}

// Ce qui peut changer sur une ligne ; le module visé reste le même.
export interface WishlistChange {
  blueprint: string | null
  rolls: number[]
  experimental: string | null
}

// --- Recettes hors modules de vaisseau ---

// kind : SUIT_WEAPON_UPGRADE, ON_FOOT_MODIFICATION, SYNTHESIS ou TECHNOLOGY_BROKER.
// grade : 2 à 5 pour une combinaison ou une arme, 1 à 3 pour une synthèse, null sinon.
export interface CraftKey {
  kind: string
  target: string
  name: string
  grade: number | null
}

export interface CraftRecipe extends CraftKey {
  ingredients: BlueprintIngredient[]
  engineers: string[]
  effects: BlueprintEffect[]
}

export interface CraftWish extends CraftKey {
  commanderFid: string
  quantity: number
}

// complete faux : la recette manque aux données, ses matériaux ne sont pas comptés ; engineers vide : aucun n'est requis.
export interface ShoppingCraft extends CraftKey {
  complete: boolean
  engineers: LineEngineer[]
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

// Onglet de la liste de courses : un vaisseau ou un projet, jamais les deux ; aucun : toute la wishlist.
export interface ShoppingFilter {
  shipId: number | null
  buildId: number | null
  label: string
}

// distance : al depuis le commandant ; distanceToArrival : secondes-lumière depuis l'étoile.
export interface NearestTrader {
  family: string
  station: string
  system: string
  distance: number
  distanceToArrival: number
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
  crafts: ShoppingCraft[]
  trades: MaterialTrade[]
}

// --- Ordre de passage chez les ingénieurs ---

// distance : depuis l'arrêt précédent (al). missing : unités absentes du stock une fois servis les arrêts précédents.
export interface EngineerVisit {
  engineer: string
  distance: number
  lineIds: number[]
  crafts: ShoppingCraft[]
  missing: number
}

// lineIds et crafts vides : simple prérequis d'un autre ingénieur.
export interface EngineerUnlock {
  engineer: string
  lineIds: number[]
  crafts: ShoppingCraft[]
}

export interface UnlockItem {
  symbol: string
  name: string
  nameFr: string | null
  needed: number
  owned: number
}

// step : prochaine étape, DISCOVER, MEET, UNLOCK, DONE ou BARRED. distance : depuis le commandant (al).
export interface EngineerCard {
  name: string
  system: string | null
  base: string | null
  permitRequired: boolean
  odyssey: boolean
  distance: number
  progress: string | null
  rank: number | null
  step: string
  referrers: string[]
  meeting: string | null
  unlock: string | null
  reputation: string | null
  unlockItems: UnlockItem[]
}

export interface EngineerPlan {
  commanderFid: string
  visits: EngineerVisit[]
  unlocks: EngineerUnlock[]
  engineers: EngineerCard[]
}

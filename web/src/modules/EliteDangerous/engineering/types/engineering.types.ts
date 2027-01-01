// Plans, wishlist, liste de courses et ordre de passage, tels que l'API les rend.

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

// rolls : essais pour les grades 1 à 5, 0 pour un grade non voulu.
// manualRolls : réglés à la main ; faux, l'API les calcule selon le rang chez l'ingénieur et ne retient que les grades voulus.
export interface NewWishlistLine {
  commanderFid: string
  shipId: number | null
  slot: string | null
  module: string | null
  target: string
  blueprint: string | null
  rolls: number[]
  manualRolls: boolean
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
  manualRolls: boolean
  experimental: string | null
}

// rolls : seuls les grades voulus (non nuls) comptent. wholeWishlist : ligne comptée parmi toute la wishlist, sinon dans son seul projet.
export interface AutomaticRollsQuery {
  blueprint: string
  rolls: number[]
  experimental: string | null
  wholeWishlist: boolean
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
  readiness: Readiness | null
}

// --- Liste de courses ---

export interface MissingMaterial {
  symbol: string
  name: string
  nameFr: string | null
  count: number
}

// status : READY, LACKING, AFTER_LINE (un autre module doit monter l'ingénieur avant) ou LOCKED (ingénieur à débloquer).
// reachableGrade : grade faisable d'une ligne incomplète. needsTrades : ce qui est faisable passe d'abord par un courtier.
// missing : ce qui manque encore une fois les échanges faits.
export interface Readiness {
  status: string
  needsTrades: boolean
  reachableGrade: number | null
  afterLineId: number | null
  missing: MissingMaterial[]
}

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

// category : ligne du matériau chez le courtier.
export interface TradeSide {
  symbol: string
  name: string
  nameFr: string | null
  category: string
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

// rolls : essais à prévoir pour les grades 1 à 5, dans l'onglet demandé.
// topGrade null : expérimental seul ; complete faux : une recette manque aux données, ses matériaux ne sont pas comptés, readiness est null.
export interface ShoppingLine {
  lineId: number
  topGrade: number | null
  rolls: number[]
  complete: boolean
  engineers: LineEngineer[]
  readiness: Readiness | null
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

// distance : depuis l'arrêt précédent (al). shipId, buildId : vaisseau ou projet amélioré. ready : travaux faisables, échanges compris.
export interface EngineerVisit {
  engineer: string
  distance: number
  shipId: number | null
  buildId: number | null
  lineIds: number[]
  crafts: ShoppingCraft[]
  ready: number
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

// Base de connaissances exobiologie (data/species.json, genera.json) et entrées / sorties de la prédiction.

export type ColourBasis = 'star' | 'element' | 'none'

export interface Genus {
  // Nom anglais : « Stratum », « Brain Trees ».
  name: string
  // Distance minimale entre deux échantillons d'une même espèce, en mètres.
  colonyRangeM: number
  // Symbole du genre dans SAASignalsFound.Genuses[].Genus.
  codex: string | null
  // Brain Trees et Sinuous Tubers : plusieurs espèces possibles sur un même astre.
  multipleSpeciesPerBody: boolean
}

export interface Variant {
  // Classe d'étoile (« K ») ou élément (« Antimony »).
  key: string
  colour: string
}

export type VolcanismKind = 'any' | 'none' | 'required' | 'match'

// Contrainte de volcanisme, testée sur le texte Scan.Volcanism en minuscules (vide = aucun volcanisme).
export interface VolcanismRule {
  kind: VolcanismKind
  contains: string[]
  equals: string[]
  // Avec « match » : accepte aussi l'absence de volcanisme.
  orNone: boolean
}

export interface RegionRule {
  inside: number[] | null
  outside: number[] | null
}

export interface StarRequirement {
  // « B », « AeBe », « N », « D »…
  starClass: string
  luminosity: string | null
}

export interface AtmosphereShare {
  gas: string
  percent: number
}

// Un jeu de règles : conditions où l'espèce a été trouvée. null = pas de contrainte.
// Unités : g = SurfaceGravity / JOURNAL_G_MS2, atm = SurfacePressure / JOURNAL_ATM_PA, K, secondes-lumière.
export interface RuleSet {
  atmospheres: string[] | null
  bodyTypes: string[] | null
  minGravityG: number | null
  maxGravityG: number | null
  minTempK: number | null
  maxTempK: number | null
  minPressureAtm: number | null
  // Exclusive.
  maxPressureAtm: number | null
  volcanism: VolcanismRule
  regions: RegionRule | null
  minAtmospherePct: AtmosphereShare[]
  starInSystem: StarRequirement[] | null
  parentStar: StarRequirement[] | null
  systemBodyTypes: string[] | null
  // « all » (grande nébuleuse ou nébuleuse planétaire) ou « large ».
  nebula: string | null
  guardian: boolean
  tuberZones: string[] | null
  system: string | null
  maxOrbitalPeriodS: number | null
  minDistanceLs: number | null
}

export type Certainty = 'low' | 'medium' | 'high'

export interface Species {
  genus: string
  // Nom complet anglais : « Stratum Tectonicas ».
  name: string
  // Valeur de base chez Vista Genomics.
  value: number
  // Symbole de l'espèce (ScanOrganic.Species).
  codex: string
  colonyRangeM: number
  certainty: Certainty
  thargoid: boolean
  rulesets: RuleSet[]
  // Critères plus larges (srvsurvey_crosscheck), seulement les champs qu'ils contraignent.
  crosscheck: RuleSet | null
  colourBasis: ColourBasis
  variants: Variant[]
  aliases: string[]
}

export interface StarFacts {
  // StarType du journal : « K », « DA », « M_RedGiant ».
  starType: string
  luminosity: string | null
}

export type ParentKind = 'star' | 'planet' | 'barycentre' | 'ring'

// Un élément de Scan.Parents.
export interface ParentRef {
  kind: ParentKind
  id: number
}

// Une étoile du système, pour retrouver les étoiles parentes d'un astre.
export interface SystemStar {
  bodyId: number
  // Premier élément de ses propres Parents (ce autour de quoi elle tourne).
  parent: ParentRef | null
  distanceLs: number
  facts: StarFacts
}

export interface GasShare {
  name: string
  percent: number
}

// Ce que l'on sait d'un astre posable ; une valeur absente rend seulement la prédiction moins précise.
export interface BodyFacts {
  planetClass: string
  atmosphereType: string | null
  // Texte Atmosphere, utilisé si AtmosphereType manque.
  atmosphere: string | null
  atmosphereComposition: GasShare[]
  gravityG: number | null
  temperatureK: number | null
  pressureAtm: number | null
  volcanism: string | null
  landable: boolean
  materials: GasShare[]
  // Étoiles qui décident de la couleur, la plus proche d'abord, puis l'étoile principale.
  parentStars: StarFacts[]
  distanceFromArrivalLs: number
  systemName: string
  starPos: number[] | null
  // Région galactique : nom, symbole « $Codex_RegionName_18; » ou numéro.
  region: string | null
  bioSignalCount: number | null
  systemStars: StarFacts[]
  systemBodyClasses: string[]
  orbitalPeriodS: number | null
  // Inconnu sans catalogue de nébuleuses.
  nearNebula: boolean | null
}

// Une espèce candidate pour un astre.
export interface Prediction {
  genus: string
  species: string
  // Valeur de base chez Vista Genomics.
  value: number
  colonyRangeM: number
  // Probabilité que l'espèce soit sur l'astre, de 0 à 1.
  likelihood: number
  // Couleur prévue, quand elle est connue.
  variant: string | null
  // Genre confirmé par le scan de surface (DSS).
  confirmedGenus: boolean
}

// probable : avant le DSS ; confirmed : genre vu au DSS, espèce encore supposée ; sampled / analysed : scannée au sol.
export type ExobioState = 'probable' | 'confirmed' | 'sampled' | 'analysed'

// Une espèce affichée pour un astre.
export interface ExobioLine {
  genus: string
  species: string
  state: ExobioState
  // Probabilité de 0 à 1 (1 une fois scannée).
  likelihood: number
  // Valeur à la vente, bonus de première découverte compris s'il est probable.
  payout: number
  // payout × probabilité.
  expectedValue: number
  colour: string | null
  // Échantillons pris (0 à 3).
  samples: number
  // Bonus ×5 de premier enregistrement probable, compris dans payout.
  bonus: boolean
}

export interface BodyExobiology {
  lines: ExobioLine[]
  // Par genre, l'espèce masquée par le filtre plus probable que celles affichées (grisée, hors totaux).
  maskedFavourites: ExobioLine[]
  // Signaux biologiques de l'astre : nombre de genres présents.
  signals: number
}

// Position à la surface d'un astre, lue dans Status.json.
export interface SurfacePosition {
  bodyName: string
  latitude: number
  longitude: number
  // Cap en degrés : 0 = nord, 90 = est.
  heading: number
  radiusM: number
}

export interface SamplePoint {
  latitude: number
  longitude: number
}

// Prélèvement lu dans le journal (ScanOrganic).
export interface OrganicSampleScan {
  scanType: 'Log' | 'Sample' | 'Analyse'
  systemAddress: number
  bodyId: number
  // Symbole de l'espèce : « $Codex_Ent_Stratum_07_Name; ».
  speciesSymbol: string
  speciesLabel: string
}

// Série de prélèvements d'une espèce, du premier (Log) jusqu'à l'analyse.
export interface SamplingSeries {
  systemAddress: number
  bodyId: number
  // Astre de la série, pour ne mesurer qu'à sa surface ; null si inconnu (prélèvement fait Tools fermé).
  bodyName: string | null
  speciesSymbol: string
  species: string
  value: number | null
  colonyRangeM: number | null
  // Prélèvements faits, de 1 à 3 ; à 3, la série attend encore son analyse.
  stage: number
  // Positions des prélèvements faits pendant que Tools tournait.
  points: SamplePoint[]
}

// Prélèvement placé autour du commandant, en mètres : x vers la droite, y droit devant.
export interface SampleMark {
  x: number
  y: number
  distanceM: number
}

// Espèce analysée (3 prélèvements) et pas encore vendue chez Vista Genomics.
export interface UnsoldSample {
  speciesSymbol: string
  species: string
  bodyName: string | null
  value: number
  bonusExpected: boolean
}

// Une espèce d'une vente chez Vista Genomics.
export interface SoldSample {
  speciesSymbol: string
  speciesLabel: string
  bonus: boolean
}

// Rappel affiché à quai d'une station Vista Genomics.
export interface UnsoldReminder {
  count: number
  total: number
}

// Historique envoyé à l'API (statistiques) : format des routes /elite-dangerous/exobiology, envoyé par lots d'un même
// commandant. Le FID identifie le commandant, son nom peut changer.
export interface Commander {
  fid: string
  name: string
}

export interface ExobioSampleRecord {
  sampledAt: string
  scanType: OrganicSampleScan['scanType']
  genusSymbol: string
  speciesSymbol: string
  speciesName: string
  variantSymbol: string
  variantName: string
  systemAddress: number
  systemName: string | null
  bodyId: number
  bodyName: string | null
  // Valeur de base, sans le bonus.
  expectedValue: number
  bonusExpected: boolean
}

export interface ExobioSaleRecord {
  soldAt: string
  marketId: number
  stationName: string | null
  // Position dans la vente : une vente peut contenir deux fois la même espèce.
  lineIndex: number
  genusSymbol: string
  speciesSymbol: string
  speciesName: string
  variantSymbol: string
  variantName: string
  value: number
  bonus: number
}

export interface ExobioDeathRecord {
  diedAt: string
  lostCount: number
  // Bonus ×5 attendu compris.
  lostExpectedValue: number
}

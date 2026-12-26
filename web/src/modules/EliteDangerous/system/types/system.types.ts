import type { GasShare, ParentRef } from '@/modules/EliteDangerous/exobiology/types/exobiology.types'

// Contenu du système où se trouve le commandant, appris au fil des scans.
export interface CurrentSystem {
  id64: number
  name: string
  // Coordonnées galactiques (StarPos) ; null si le système est connu sans saut (relecture partielle).
  starPos: number[] | null
  // Habité : pas de bonus de première découverte en exobiologie.
  populated: boolean
  // Classe de l'étoile d'arrivée annoncée par le saut (« A », « K_OrangeGiant ») ; null sans saut (carrier, connexion).
  jumpStarClass: string | null
  // Nombre d'astres annoncé par le scan de découverte (klaxon) ; null avant.
  bodyCount: number | null
  allBodiesFound: boolean
  bodies: SystemBody[]
}

export type BodyKind = 'star' | 'planet'

export interface SystemBody {
  bodyId: number
  name: string
  // Nom sans celui du système : « B 3 a ».
  shortName: string
  // null tant que l'astre n'a pas été scanné (signaux connus avant le scan).
  kind: BodyKind | null
  // Classe d'étoile (« K », « DA ») ou de planète (« Icy body »), telle que donnée par le jeu.
  type: string | null
  distanceLs: number | null
  landable: boolean
  terraformable: boolean
  // Déjà découvert ou cartographié par un autre commandant.
  wasDiscovered: boolean | null
  wasMapped: boolean | null
  biologicalSignals: number
  geologicalSignals: number
  // Genres biologiques, connus après le scan de surface (DSS).
  genera: GenusSignal[]
  // Détails du scan utiles à la prédiction exobiologique ; null avant le scan.
  details: BodyDetails | null
  // Espèces scannées au sol, dans l'ordre des premiers échantillons.
  organics: OrganicScan[]
  // Base de la galaxie (« spansh », « edsm ») qui a fourni l'astre tant que le commandant ne l'a pas scanné ; null sinon.
  knownFrom: string | null
}

export interface GenusSignal {
  // Symbole du jeu : « $Codex_Ent_Stratum_Genus_Name; ».
  symbol: string
  label: string
}

// Ce que le scan dit de l'astre au-delà de son type, tel que donné par le jeu.
export interface BodyDetails {
  parents: ParentRef[]
  // Classe de luminosité d'une étoile (« Va »).
  luminosity: string | null
  atmosphereType: string | null
  atmosphere: string | null
  atmosphereComposition: GasShare[]
  // SurfaceGravity en m/s², SurfacePressure en Pa.
  gravity: number | null
  temperatureK: number | null
  pressure: number | null
  volcanism: string | null
  materials: GasShare[]
  orbitalPeriodS: number | null
  // Un commandant a déjà marché dessus.
  wasFootfalled: boolean | null
  // Masse en masses terrestres (planète) ou solaires (étoile), pour la valeur de l'astre.
  massEm: number | null
  stellarMass: number | null
}

export type OrganicScanType = 'Log' | 'Sample' | 'Analyse'

export interface OrganicScan {
  // Symbole de l'espèce : « $Codex_Ent_Stratum_07_Name; ».
  species: string
  speciesLabel: string
  variantLabel: string | null
  // Échantillons pris, de 1 à 3.
  samples: number
  // Analyse terminée, quelques secondes après le 3e échantillon : avant, l'espèce peut encore être perdue.
  analysed: boolean
  // Espèce déjà enregistrée dans le codex du commandant.
  wasLogged: boolean | null
}

export interface ScannedBody {
  bodyId: number
  name: string
  kind: BodyKind
  type: string
  distanceLs: number
  landable: boolean
  terraformable: boolean
  wasDiscovered: boolean | null
  wasMapped: boolean
  details: BodyDetails
}

export interface BodySignals {
  bodyId: number
  name: string
  biological: number
  geological: number
  // Vide tant que le scan de surface n'a pas été fait.
  genera: GenusSignal[]
}

export interface OrganicSample {
  bodyId: number
  scanType: OrganicScanType
  species: string
  speciesLabel: string
  variantLabel: string | null
  wasLogged: boolean | null
}

// Catégories du filtre des astres (page et overlay).
export type BodyCategory = 'bio' | 'geo' | 'terraformable' | 'notable'

export interface BodyFilter {
  // Aucune catégorie cochée : tout le système.
  categories: BodyCategory[]
  // Espèces décochées (nom complet anglais) : hors des listes et des totaux.
  excludedSpecies: string[]
}

// Ce qu'une mort ferait perdre : prélèvements et découvertes non vendus (mêmes calculs que le tableau de bord).
export interface AtStake {
  samplesTotal: number
  samplesCount: number
  discoveriesTotal: number
  discoveriesSystems: number
}

// Astres d'un système déjà connus d'une base de la galaxie (API), aux unités du journal.
export interface KnownSystem {
  id64: number
  name: string
  source: string
  bodies: KnownBody[]
}

export interface KnownBody {
  bodyId: number
  name: string
  kind: BodyKind
  type: string
  distanceLs: number | null
  landable: boolean
  terraformable: boolean
  parents: ParentRef[]
  luminosity: string | null
  atmosphere: string | null
  atmosphereComposition: GasShare[]
  gravity: number | null
  temperatureK: number | null
  pressure: number | null
  volcanism: string | null
  materials: GasShare[]
  orbitalPeriodS: number | null
  massEm: number | null
  stellarMass: number | null
  biologicalSignals: number
  geologicalSignals: number
  // Symboles des genres : « $Codex_Ent_Stratum_Genus_Name; ».
  genera: string[]
  // Dernière donnée reçue par la base sur l'astre (ISO).
  updatedAt: string | null
}

// Foulé selon les messages EDDN archivés ; null si aucune donnée exploitable.
export interface BodyFootfall {
  bodyId: number
  wasFootfalled: boolean | null
  seenAt: string | null
}

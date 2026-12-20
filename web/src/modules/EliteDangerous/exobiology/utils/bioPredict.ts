import type {
  BodyFacts, ParentRef, Prediction, RegionRule, RuleSet, Species, StarFacts, StarRequirement, SystemStar, VolcanismRule,
} from '@/modules/EliteDangerous/exobiology/types/exobiology.types'
import { allGenera, FIRST_LOGGED_BONUS_FACTOR, findGenus, regionId, speciesInGenus } from './exobioKnowledge'

// Prédiction des espèces d'un astre : chaque espèce est notée contre ses jeux de règles (limites souples), puis les
// genres reçoivent une probabilité de présence bornée par le nombre de signaux, partagée entre leurs espèces.

// Présence maximale d'un genre non confirmé par le DSS (les règles peuvent se tromper).
export const PRESENCE_CAP = 0.97
const MIN_SCORE = 0.02
const MIN_SHARE = 0.03
const MIN_LIKELIHOOD = 0.01

// Coûts des écarts, en nats : une contrainte manquée coûte exp(-v).
const V_WIDENED = 1.2
const V_WIDENED_MIXED = 2.4
const V_HARD = 8.0
const V_RICH = 3.0
const V_RELATED_BODY = 4.5
const V_VOLCANISM = 3.0
const V_REGION = 5.0
const V_STAR = 3.0
const V_SYSTEM_BODY = 2.5
const V_NEBULA = 4.0
const V_ZONE = 6.0
const V_SYSTEM = 20.0
const V_ORBIT = 3.0
const V_COLOUR = 2.0
const V_AIRLESS = 1.0
const V_NUMERIC_CAP = 8.0

// Facteurs pour les contraintes invérifiables.
const U_REGION_IN = 0.5
const U_REGION_OUT = 0.8
const U_NEBULA = 0.3
const U_ZONE = 0.25
const U_STAR = 0.5
const U_SYSTEM_BODY = 0.5
const U_COMPOSITION = 0.7
const U_ORBIT = 0.7

const TOL_PRESSURE_LN = 0.1
const TOL_COMPOSITION_PCT = 0.02
const TOL_DISTANCE_REL = 0.05
const AIRLESS_ATM = 1e-6

type Tolerance = (limit: number, width: number | null) => number

function tolTemp(limit: number, width: number | null): number {
  return width !== null ? 0.5 + 0.02 * width : 0.75 + 0.005 * Math.abs(limit)
}

function tolGravity(limit: number, width: number | null): number {
  return width !== null ? 0.003 + 0.03 * width : 0.005 + 0.02 * Math.abs(limit)
}

// Fréquence des genres, pour départager avant le DSS quand il y a plus de genres possibles que de signaux.
function genusPrior(genus: string): number {
  if (genus === 'Bacterium' || genus === 'Radicoida') return 1.0
  if (genus === 'Stratum' || genus === 'Fonticulua') return 0.8
  if (['Tussock', 'Osseus', 'Fungoida', 'Frutexa', 'Concha', 'Tubus', 'Aleoida', 'Cactoida'].includes(genus)) return 0.5
  if (['Clypeus', 'Recepta', 'Fumerola', 'Electricae'].includes(genus)) return 0.35
  return 0.15
}

// ---- Bonus et valeurs ----

// Bonus de première découverte probable : système inhabité, astre jamais foulé, espèce pas encore enregistrée.
export function firstLoggedBonusLikely(bodyWasFootfalled: boolean | null, systemPopulated: boolean, wasLogged: boolean | null): boolean {
  return wasLogged !== true && !systemPopulated && bodyWasFootfalled === false
}

export function payout(baseValue: number, firstLoggedBonus: boolean): number {
  return firstLoggedBonus ? baseValue * (1 + FIRST_LOGGED_BONUS_FACTOR) : baseValue
}

// Valeur pondérée par la probabilité ; la somme sur un astre donne sa valeur attendue.
export function expectedValue(prediction: Prediction, bonus: boolean): number {
  const likelihood = Number.isFinite(prediction.likelihood) ? Math.min(1, Math.max(0, prediction.likelihood)) : 0
  return Math.round(payout(prediction.value, bonus) * likelihood)
}

// ---- Étoiles parentes ----

// Ordre de luminosité des classes (plus petit = plus brillant), pour choisir l'étoile dominante d'un barycentre.
function brightnessRank(starType: string): number {
  if (starType === 'TTS') return 5
  if (starType === 'AeBe') return 2
  if (starType === 'H' || starType === 'SupermassiveBlackHole' || starType === 'X') return 12
  const ranks: Record<string, number> = { O: 0, B: 1, W: 1, A: 2, F: 3, G: 4, K: 5, M: 6, C: 6, S: 6, L: 7, T: 8, Y: 9, D: 10, N: 11 }
  return ranks[starType.charAt(0)] ?? 12
}

function sameParent(a: ParentRef | null, b: ParentRef): boolean {
  return a !== null && a.kind === b.kind && a.id === b.id
}

// Étoiles qui décident de la couleur, la plus proche d'abord : la chaîne des Parents, puis l'étoile principale.
export function resolveParentStars(parents: ParentRef[], stars: SystemStar[]): StarFacts[] {
  const picked: SystemStar[] = []
  const push = (star: SystemStar) => {
    if (!picked.some(p => p.bodyId === star.bodyId)) picked.push(star)
  }
  for (const parent of parents) {
    if (parent.kind === 'star') {
      const star = stars.find(s => s.bodyId === parent.id)
      if (star) push(star)
    } else if (parent.kind === 'barycentre') {
      const orbiting = stars.filter(s => sameParent(s.parent, parent))
        .sort((a, b) => brightnessRank(a.facts.starType) - brightnessRank(b.facts.starType))
      for (const star of orbiting) push(star)
    }
  }
  const primary = stars.find(s => s.bodyId === 0)
    ?? stars.filter(s => s.distanceLs <= 0).sort((a, b) => a.bodyId - b.bodyId)[0]
  if (primary) push(primary)
  return picked.map(star => star.facts)
}

function starColourKey(starType: string): string | null {
  const keys: Record<string, string> = {
    O: 'O', B: 'B', B_BlueWhiteSuperGiant: 'B', A: 'A', A_BlueWhiteSuperGiant: 'A', F: 'F', F_WhiteSuperGiant: 'F',
    G: 'G', G_WhiteSuperGiant: 'G', K: 'K', K_OrangeGiant: 'K', M: 'M', M_RedGiant: 'M', M_RedSuperGiant: 'M',
    L: 'L', T: 'T', Y: 'Y', TTS: 'TTS', AeBe: 'Ae', N: 'N',
  }
  if (keys[starType]) return keys[starType]
  if (starType.startsWith('W')) return 'W'
  if (starType.startsWith('D')) return 'D'
  return null
}

// ---- Contexte ----

interface Context {
  facts: BodyFacts
  atmosphere: string
  volcanism: string
  region: number | null
  materials: string[]
  guardian: boolean | null
  tuberZones: string[] | null
}

interface Bubble { pos: number[]; radiusLy: number }
interface TuberZone { name: string; pos: number[]; minLy: number; maxLy: number }

// Bulles des ruines Gardiens exigées par les Brain Trees.
const GUARDIAN_BUBBLES: Bubble[] = [
  { pos: [-840.65625, -561.15625, 13361.8125], radiusLy: 750 },
  { pos: [1099.21875, -146.6875, -133.59375], radiusLy: 750 },
  { pos: [-5493.09375, -589.28125, 10424.4375], radiusLy: 100 },
  { pos: [1220.40625, -694.625, 12312.8125], radiusLy: 100 },
  { pos: [4949.9375, 164.0, 20640.125], radiusLy: 100 },
  { pos: [-9294.875, -458.40625, 7905.71875], radiusLy: 100 },
  { pos: [8579.96875, -138.96875, 2701.375], radiusLy: 100 },
  { pos: [14574.15625, -259.625, 3511.90625], radiusLy: 100 },
]

// Zones des Sinuous Tubers : bandes de distance autour d'un centre.
const TUBER_ZONES: TuberZone[] = [
  { name: 'Arcadian Stream', pos: [8885.0, -20.0, 20535.0], minLy: 200, maxLy: 600 },
  { name: 'Empyrean Straits', pos: [4325.0, 400.0, 21185.0], minLy: 200, maxLy: 400 },
  { name: 'Galactic Center', pos: [44.5, 492.7, 25916.0], minLy: 500, maxLy: 1000 },
  { name: 'Hawking A', pos: [5788.0, 150.0, 6335.0], minLy: 150, maxLy: 600 },
  { name: 'Hawking B', pos: [9990.0, -40.0, 8335.0], minLy: 200, maxLy: 600 },
  { name: 'Inner Orion Spur', pos: [-3485.0, 39.0, 7320.0], minLy: 200, maxLy: 600 },
  { name: 'Inner O-P Conflux', pos: [-13245.0, -80.0, 30285.0], minLy: 350, maxLy: 750 },
  { name: 'Inner S-C Arm A', pos: [-1600.0, -37.0, 10720.0], minLy: 200, maxLy: 600 },
  { name: 'Inner S-C Arm B 1', pos: [-6645.0, 0.0, 12590.0], minLy: 150, maxLy: 300 },
  { name: 'Inner S-C Arm B 2', pos: [-6645.0, 0.0, 12590.0], minLy: 200, maxLy: 600 },
  { name: 'Inner S-C Arm C', pos: [-9355.0, -50.0, 17175.0], minLy: 200, maxLy: 600 },
  { name: 'Inner S-C Arm D', pos: [-12000.0, 232.0, 22670.0], minLy: 300, maxLy: 400 },
  { name: 'Izanami', pos: [-4610.0, 370.0, 37225.0], minLy: 200, maxLy: 750 },
  { name: 'Norma Arm A', pos: [3722.6, 200.0, 16441.0], minLy: 500, maxLy: 1000 },
  { name: 'Norma Arm B', pos: [3740.0, 175.0, 16460.0], minLy: 200, maxLy: 500 },
  { name: 'Norma Expanse A', pos: [4245.0, -42.0, 12071.0], minLy: 200, maxLy: 600 },
  { name: 'Norma Expanse B', pos: [5580.0, 40.0, 11727.0], minLy: 150, maxLy: 250 },
  { name: 'Odin A', pos: [-7945.0, 230.0, 28025.0], minLy: 750, maxLy: 1000 },
  { name: 'Odin B', pos: [-5329.0, -68.0, 18647.0], minLy: 200, maxLy: 600 },
  { name: 'Ryker A', pos: [1715.0, 766.0, 34070.0], minLy: 250, maxLy: 750 },
  { name: 'Ryker B', pos: [-1445.0, 345.0, 30345.0], minLy: 750, maxLy: 1500 },
  { name: 'Trojan Belt', pos: [18600.0, 65.0, 31750.0], minLy: 250, maxLy: 500 },
]

function distance(a: number[], b: number[]): number {
  return Math.hypot(a[0] - b[0], a[1] - b[1], a[2] - b[2])
}

function makeContext(facts: BodyFacts): Context {
  const rawVolcanism = (facts.volcanism ?? '').trim().toLowerCase()
  const pos = facts.starPos
  return {
    facts,
    atmosphere: normaliseAtmosphere(facts),
    volcanism: rawVolcanism === 'no volcanism' || rawVolcanism === 'none' ? '' : rawVolcanism,
    region: facts.region ? regionId(facts.region) : null,
    materials: facts.materials.filter(material => material.percent > 0).map(material => material.name.toLowerCase()),
    guardian: pos ? GUARDIAN_BUBBLES.some(bubble => distance(pos, bubble.pos) <= bubble.radiusLy) : null,
    tuberZones: pos
      ? TUBER_ZONES.filter(zone => { const d = distance(pos, zone.pos); return d >= zone.minLy && d <= zone.maxLy }).map(zone => zone.name)
      : null,
  }
}

// AtmosphereType, sinon le texte (« thin carbon dioxide-rich atmosphere » → « CarbonDioxideRich ») ; « None » sans air.
function normaliseAtmosphere(facts: BodyFacts): string {
  const type = (facts.atmosphereType ?? '').trim()
  if (type !== '') {
    const lower = type.toLowerCase()
    return lower === 'none' || lower === 'noatmosphere' ? 'None' : type
  }
  if (facts.atmosphere === null) return 'None'
  let text = facts.atmosphere.trim().toLowerCase()
  for (const prefix of ['hot ', 'thick ', 'thin ']) {
    if (text.startsWith(prefix)) text = text.slice(prefix.length)
  }
  text = text.replace(/( atmosphere)+$/, '').trim()
  if (text === '' || text === 'no' || text === 'none') return 'None'
  let rich = false
  if (text.endsWith('-rich')) { text = text.slice(0, -5); rich = true } else if (text.endsWith(' rich')) { text = text.slice(0, -5); rich = true }
  const name = text.split(/\s+/).filter(word => word !== '').map(word => word.charAt(0).toUpperCase() + word.slice(1)).join('')
  return rich ? `${name}Rich` : name
}

// ---- Notation ----

interface Fit {
  v: number
  u: number
  widenCost: number
}

function newFit(widenCost: number): Fit {
  return { v: 0, u: 1, widenCost }
}

function fitScore(fit: Fit): number {
  return fit.u * Math.exp(-fit.v)
}

function miss(fit: Fit, v: number): void {
  fit.v += Number.isFinite(v) ? Math.max(0, v) : V_NUMERIC_CAP
}

// Champ refusé par le jeu de règles ; vCross = écart aux critères larges quand ils contraignent ce champ.
function field(fit: Fit, vRule: number, vCross: number | null): void {
  if (vRule <= 0) return
  if (vCross !== null && fit.widenCost + vCross < vRule) miss(fit, fit.widenCost + vCross)
  else miss(fit, vRule)
}

function unknown(fit: Fit, u: number): void {
  fit.u *= u
}

interface Scored {
  species: Species
  score: number
}

function scoreSpecies(species: Species, ctx: Context): Scored {
  const atmosphereOk = (rule: RuleSet) => rule.atmospheres === null || vAtmosphere(rule.atmospheres, ctx) === 0
  const covered = species.rulesets.some(atmosphereOk)
  const crossAtmospheres = species.crosscheck?.atmospheres ?? null
  const widenCost = crossAtmospheres !== null && crossAtmospheres.length > 1 ? V_WIDENED_MIXED : V_WIDENED
  let best: Fit | null = null
  for (const rule of species.rulesets) {
    // Les critères larges élargissent le jeu de règles de l'atmosphère de l'astre, ou tous si aucun ne la couvre.
    const cross = species.crosscheck !== null && (!covered || atmosphereOk(rule)) ? species.crosscheck : null
    const fit = evalRule(rule, cross, widenCost, ctx)
    // À égalité, le premier jeu de règles l'emporte.
    if (best === null || fitScore(fit) > fitScore(best)) best = fit
  }
  const fit = best ?? { v: V_HARD, u: 1, widenCost }
  if (colourAvailable(species, ctx) === false) miss(fit, V_COLOUR)
  return { species, score: fitScore(fit) }
}

// false quand aucune étoile parente (ou aucun élément) n'a de variante connue de l'espèce ; null si inconnu.
function colourAvailable(species: Species, ctx: Context): boolean | null {
  if (species.colourBasis === 'none' || species.variants.length === 0) return null
  if (species.colourBasis === 'star') {
    let keyed = false
    for (const star of ctx.facts.parentStars) {
      const key = starColourKey(star.starType)
      if (key === null) continue
      if (findVariant(species, key) !== null) return true
      keyed = true
    }
    return keyed ? false : null
  }
  if (ctx.materials.length === 0) return null
  return species.variants.some(variant => ctx.materials.includes(variant.key.toLowerCase()))
}

function findVariant(species: Species, key: string): string | null {
  return species.variants.find(variant => variant.key.toLowerCase() === key.toLowerCase())?.colour ?? null
}

// Couleur prévue quand une seule est possible.
function colourFor(species: Species, ctx: Context): string | null {
  if (species.colourBasis === 'none' || species.variants.length === 0) return null
  if (species.colourBasis === 'star') {
    for (const star of ctx.facts.parentStars) {
      const key = starColourKey(star.starType)
      if (key === null) continue
      const colour = findVariant(species, key)
      if (colour !== null) return colour
    }
    return null
  }
  const options = species.variants.filter(variant => ctx.materials.includes(variant.key.toLowerCase()))
  return options.length === 1 ? options[0].colour : null
}

function evalRule(rule: RuleSet, cross: RuleSet | null, widenCost: number, ctx: Context): Fit {
  const f = ctx.facts
  const fit = newFit(widenCost)

  if (rule.atmospheres !== null) {
    const crossList = cross?.atmospheres ?? null
    field(fit, vAtmosphere(rule.atmospheres, ctx), crossList !== null ? vAtmosphere(crossList, ctx) : null)
  }
  if (rule.bodyTypes !== null) {
    const crossList = cross?.bodyTypes ?? null
    field(fit, vBody(rule.bodyTypes, f.planetClass), crossList !== null ? vBody(crossList, f.planetClass) : null)
  }
  if (f.gravityG !== null) {
    rangeField(fit, f.gravityG, rule.minGravityG, rule.maxGravityG, cross ? [cross.minGravityG, cross.maxGravityG] : null, tolGravity)
  }
  if (f.temperatureK !== null) {
    rangeField(fit, f.temperatureK, rule.minTempK, rule.maxTempK, cross ? [cross.minTempK, cross.maxTempK] : null, tolTemp)
  }
  if (f.pressureAtm !== null) {
    const p = f.pressureAtm
    const v = vPressure(p, rule.minPressureAtm, rule.maxPressureAtm)
    if (v > 0) {
      const below = rule.minPressureAtm !== null && p < rule.minPressureAtm
      const crossConstrains = cross !== null && (below ? cross.minPressureAtm !== null : cross.maxPressureAtm !== null)
      field(fit, v, crossConstrains && cross ? vPressure(p, cross.minPressureAtm, cross.maxPressureAtm) : null)
    }
  }
  if (!volcanismOk(rule.volcanism, ctx.volcanism)) {
    const vs = cross !== null && cross.volcanism.kind !== 'any' ? (volcanismOk(cross.volcanism, ctx.volcanism) ? 0 : V_VOLCANISM) : null
    field(fit, V_VOLCANISM, vs)
  }
  if (rule.regions !== null) {
    if (ctx.region !== null) {
      if (!regionOk(rule.regions, ctx.region)) {
        const vs = cross?.regions ? (regionOk(cross.regions, ctx.region) ? 0 : V_REGION) : null
        field(fit, V_REGION, vs)
      }
    } else if (rule.regions.inside !== null) {
      unknown(fit, U_REGION_IN)
    } else if (rule.regions.outside !== null) {
      unknown(fit, U_REGION_OUT)
    }
  }

  for (const share of rule.minAtmospherePct) {
    if (f.atmosphereComposition.length === 0) {
      unknown(fit, U_COMPOSITION)
    } else {
      const pct = f.atmosphereComposition.find(g => g.name.toLowerCase() === share.gas.toLowerCase())?.percent ?? 0
      if (pct < share.percent) miss(fit, Math.min((share.percent - pct) / TOL_COMPOSITION_PCT, V_NUMERIC_CAP))
    }
  }
  if (rule.starInSystem !== null) {
    const stars = [...f.parentStars, ...f.systemStars]
    const reqs = rule.starInSystem
    if (stars.length === 0) unknown(fit, U_STAR)
    else if (!stars.some(star => reqs.some(req => starMatches(req, star)))) miss(fit, V_STAR)
  }
  if (rule.parentStar !== null) {
    const reqs = rule.parentStar
    if (f.parentStars.length === 0) unknown(fit, U_STAR)
    else if (!f.parentStars.some(star => reqs.some(req => starMatches(req, star)))) miss(fit, V_STAR)
  }
  if (rule.systemBodyTypes !== null) {
    const classes = rule.systemBodyTypes
    if (f.systemBodyClasses.length === 0) unknown(fit, U_SYSTEM_BODY)
    else if (!f.systemBodyClasses.some(b => classes.some(c => c.toLowerCase() === b.toLowerCase()))) miss(fit, V_SYSTEM_BODY)
  }
  if (rule.nebula !== null) {
    if (f.nearNebula === false) miss(fit, V_NEBULA)
    else if (f.nearNebula === null) unknown(fit, U_NEBULA)
  }
  if (rule.guardian) {
    if (ctx.guardian === false) miss(fit, V_ZONE)
    else if (ctx.guardian === null) unknown(fit, U_ZONE)
  }
  if (rule.tuberZones !== null) {
    const zones = rule.tuberZones
    if (ctx.tuberZones === null) unknown(fit, U_ZONE)
    else if (!zones.some(zone => (ctx.tuberZones ?? []).includes(zone))) miss(fit, V_ZONE)
  }
  if (rule.system !== null && f.systemName.toLowerCase() !== rule.system.toLowerCase()) miss(fit, V_SYSTEM)
  if (rule.maxOrbitalPeriodS !== null) {
    if (f.orbitalPeriodS === null) unknown(fit, U_ORBIT)
    else if (Math.abs(f.orbitalPeriodS) > rule.maxOrbitalPeriodS) miss(fit, V_ORBIT)
  }
  if (rule.minDistanceLs !== null) {
    const d = f.distanceFromArrivalLs
    if (d < rule.minDistanceLs) miss(fit, Math.min((rule.minDistanceLs - d) / (TOL_DISTANCE_REL * Math.max(rule.minDistanceLs, 1)), V_NUMERIC_CAP))
  }
  return fit
}

function stripRich(atmosphere: string): string {
  return atmosphere.endsWith('Rich') ? atmosphere.slice(0, -4) : atmosphere
}

function vAtmosphere(list: string[], ctx: Context): number {
  if (list.some(a => a.toLowerCase() === ctx.atmosphere.toLowerCase())) return 0
  const base = stripRich(ctx.atmosphere).toLowerCase()
  const sibling = ctx.atmosphere !== 'None' && list.some(a => stripRich(a).toLowerCase() === base)
  return sibling ? V_RICH : V_HARD
}

// Classes de planètes sur lesquelles les sources se contredisent pour une même espèce.
const RELATED_BODIES: Array<[string, string]> = [
  ['Rocky body', 'High metal content body'],
  ['Icy body', 'Rocky ice body'],
  ['Rocky body', 'Rocky ice body'],
  ['High metal content body', 'Metal rich body'],
]

function relatedBody(a: string, b: string): boolean {
  const x = a.toLowerCase()
  const y = b.toLowerCase()
  return RELATED_BODIES.some(([p, q]) => (x === p.toLowerCase() && y === q.toLowerCase()) || (x === q.toLowerCase() && y === p.toLowerCase()))
}

function vBody(list: string[], planetClass: string): number {
  if (list.some(b => b.toLowerCase() === planetClass.toLowerCase())) return 0
  if (list.some(b => relatedBody(b, planetClass))) return V_RELATED_BODY
  return V_HARD
}

function vRange(x: number, min: number | null, max: number | null, tol: Tolerance): number {
  const width = min !== null && max !== null ? Math.max(0, max - min) : null
  const below = min !== null && x < min ? (min - x) / tol(min, width) : 0
  const above = max !== null && x > max ? (x - max) / tol(max, width) : 0
  return Math.min(below + above, V_NUMERIC_CAP)
}

// Les critères larges ne comptent comme preuve que du côté qu'ils contraignent.
function rangeField(fit: Fit, x: number, min: number | null, max: number | null, cross: Array<number | null> | null, tol: Tolerance): void {
  const v = vRange(x, min, max, tol)
  if (v <= 0) return
  const below = min !== null && x < min
  let vs: number | null = null
  if (cross !== null) {
    const explicit = below ? cross[0] !== null : cross[1] !== null
    if (explicit) vs = vRange(x, cross[0], cross[1], tol)
  }
  field(fit, v, vs)
}

// max est exclusif ; un max de 0 veut dire sans atmosphère.
function vPressure(p: number, min: number | null, max: number | null): number {
  let v = 0
  if (min !== null && p < min) {
    v += Math.min(Math.max(Math.log(Math.max(min, AIRLESS_ATM) / Math.max(p, AIRLESS_ATM)) / TOL_PRESSURE_LN, 0), V_NUMERIC_CAP)
  }
  if (max !== null) {
    if (max <= AIRLESS_ATM) {
      if (p > AIRLESS_ATM) v += V_AIRLESS
    } else if (p >= max) {
      v += Math.min(Math.max(Math.log(p / max) / TOL_PRESSURE_LN + 0.25, 0), V_NUMERIC_CAP)
    }
  }
  return v
}

// Région galactique acceptée par une règle d'espèce (numéros de CodexEntry.Region).
export function regionOk(rule: RegionRule, id: number): boolean {
  return (rule.inside === null || rule.inside.includes(id)) && (rule.outside === null || !rule.outside.includes(id))
}

function volcanismOk(rule: VolcanismRule, v: string): boolean {
  if (rule.kind === 'any') return true
  if (rule.kind === 'none') return v === ''
  if (rule.kind === 'required') return v !== ''
  if (v === '') return rule.orNone
  return rule.contains.some(c => v.includes(c)) || rule.equals.some(e => v === e)
}

// Géantes et supergéantes comptent pour leur classe, D/C/W sont des préfixes ; la luminosité « IV » accepte « IVa ».
function starMatches(req: StarRequirement, star: StarFacts): boolean {
  const t = star.starType
  const accepted: Record<string, string[]> = {
    A: ['A', 'A_BlueWhiteSuperGiant'], B: ['B', 'B_BlueWhiteSuperGiant'], F: ['F', 'F_WhiteSuperGiant'],
    G: ['G', 'G_WhiteSuperGiant'], K: ['K', 'K_OrangeGiant'], M: ['M', 'M_RedGiant', 'M_RedSuperGiant'],
  }
  let classOk: boolean
  if (accepted[req.starClass]) classOk = accepted[req.starClass].includes(t)
  else if (req.starClass === 'D' || req.starClass === 'C' || req.starClass === 'W') classOk = t.startsWith(req.starClass)
  else classOk = t === req.starClass
  if (!classOk) return false
  if (req.luminosity === null) return true
  return star.luminosity !== null && star.luminosity.replace(/[a-z0]+$/, '') === req.luminosity
}

// ---- Prédiction ----

interface GenusGroup {
  name: string
  weight: number
  presence: number
  known: boolean
  species: Scored[]
}

// Probabilités p_i = min(cap, λ·w_i) dont la somme vaut min(n, cap·k) : chance d'être parmi les n présents.
export function inclusionProbabilities(weights: number[], n: number, cap: number): number[] {
  const p = weights.map(() => 0)
  let free = weights.map((_, i) => i).filter(i => weights[i] > 0)
  let remaining = Math.min(n, cap * free.length)
  while (remaining > 1e-12 && free.length > 0) {
    const wsum = free.reduce((sum, i) => sum + weights[i], 0)
    const lambda = remaining / wsum
    const capped = free.filter(i => lambda * weights[i] >= cap)
    if (capped.length === 0) {
      for (const i of free) p[i] = lambda * weights[i]
      break
    }
    for (const i of capped) {
      p[i] = cap
      remaining -= cap
    }
    free = free.filter(i => !capped.includes(i))
  }
  return p
}

// Espèces candidates d'un astre, les plus probables d'abord. knownGenera : genres révélés par le DSS (symboles ou noms).
export function predict(facts: BodyFacts, knownGenera: string[]): Prediction[] {
  if (!facts.landable || (knownGenera.length === 0 && facts.bioSignalCount === 0)) return []
  const ctx = makeContext(facts)

  const known: string[] = []
  const unknownGenera: string[] = []
  for (const g of knownGenera) {
    const genus = findGenus(g)
    if (genus === null) unknownGenera.push(g)
    else if (!known.includes(genus.name)) known.push(genus.name)
  }
  const restricted = knownGenera.length > 0

  const groups: GenusGroup[] = []
  for (const genus of allGenera()) {
    const isKnown = known.includes(genus.name)
    if (restricted && !isKnown) continue
    const scored = speciesInGenus(genus.name).filter(s => !s.thargoid).map(s => scoreSpecies(s, ctx))
    // Tri stable : à score égal, l'ordre des données est gardé.
    scored.sort((a, b) => b.score - a.score)
    if (scored.length === 0) continue
    const best = scored[0].score
    const weak = best < MIN_SCORE
    let candidates: Scored[]
    if (!weak) {
      candidates = scored.filter(s => s.score >= MIN_SCORE)
    } else if (isKnown) {
      // Genre confirmé sans règle qui colle : les espèces les plus proches (à 20× du meilleur), 3 au plus.
      const floor = best / 20
      candidates = []
      for (const s of scored) {
        if (s.score < floor || candidates.length === 3) break
        candidates.push(s)
      }
    } else {
      continue
    }
    const strength = 1 - candidates.reduce((product, s) => product * (1 - Math.min(s.score, 0.999)), 1)
    groups.push({ name: genus.name, weight: genusPrior(genus.name) * strength, presence: 0, known: isKnown, species: candidates })
  }

  for (const name of known) {
    if (!groups.some(g => g.name === name)) unknownGenera.push(name)
  }

  if (restricted) {
    for (const g of groups) g.presence = 1
  } else {
    const n = facts.bioSignalCount !== null ? facts.bioSignalCount : Math.min(3, Math.max(1, groups.length * 0.5))
    const presences = inclusionProbabilities(groups.map(g => g.weight), n, PRESENCE_CAP)
    groups.forEach((g, i) => { g.presence = presences[i] })
  }

  const out: Prediction[] = []
  for (const g of groups) {
    const total = g.species.reduce((sum, s) => sum + s.score, 0)
    g.species.forEach((s, i) => {
      const share = total > 0 ? s.score / total : 1 / g.species.length
      const likelihood = g.presence * share
      const keepAnyway = i === 0 && g.known
      if (!keepAnyway && (share < MIN_SHARE || likelihood < MIN_LIKELIHOOD)) return
      out.push({
        genus: g.name,
        species: s.species.name,
        value: s.species.value,
        colonyRangeM: s.species.colonyRangeM,
        likelihood,
        variant: colourFor(s.species, ctx),
        confirmedGenus: g.known,
      })
    })
  }
  for (const g of unknownGenera) {
    const genus = findGenus(g)
    out.push({
      genus: genus?.name ?? g,
      species: `${genus?.name ?? g} (espèce inconnue)`,
      value: 0,
      colonyRangeM: genus?.colonyRangeM ?? 0,
      likelihood: 1,
      variant: null,
      confirmedGenus: true,
    })
  }
  out.sort((a, b) => b.likelihood - a.likelihood || b.value - a.value || (a.species < b.species ? -1 : a.species > b.species ? 1 : 0))
  return out
}

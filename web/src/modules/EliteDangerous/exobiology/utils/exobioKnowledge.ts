import speciesFile from '../data/species.json'
import generaFile from '../data/genera.json'
import type {
  AtmosphereShare, Certainty, ColourBasis, Genus, RegionRule, RuleSet, Species, StarRequirement, VolcanismRule,
} from '@/modules/EliteDangerous/exobiology/types/exobiology.types'

// Base de connaissances exobiologie : genres, espèces (valeurs, règles, couleurs) et régions galactiques.

// Bonus de première découverte en plus de la valeur de base (×5 au total).
export const FIRST_LOGGED_BONUS_FACTOR = 4
// SurfaceGravity du journal (m/s²) par g : les limites de gravité des données sont dans cette unité.
export const JOURNAL_G_MS2 = 9.797759
// SurfacePressure du journal (Pa) par atmosphère.
export const JOURNAL_ATM_PA = 101231.65625

// Formes brutes des fichiers JSON.
interface RawGenus {
  genus_codex?: string | null
  colony_range_m?: number
  multiple_species_possible_per_body?: boolean | null
}

type RawVolcanism = string | string[] | { contains_any?: string[]; equals_any?: string[] }
type RawStar = string | string[]

interface RawRule {
  atmospheres?: string[] | null
  body_types?: string[] | null
  min_gravity_g?: number | null
  max_gravity_g?: number | null
  min_temp_k?: number | null
  max_temp_k?: number | null
  min_pressure_atm?: number | null
  max_pressure_atm?: number | null
  volcanism?: RawVolcanism | null
  region_ids?: { in?: number[] | null; not_in?: number[] | null } | null
  min_atmosphere_component_pct?: Record<string, number> | null
  star_anywhere_in_system?: RawStar[] | null
  parent_or_primary_star?: RawStar[] | null
  system_has_body_type?: string[] | null
  nebula?: string | null
  near_guardian_ruins?: boolean | null
  tuber_zones?: string[] | null
  system?: string | null
  max_orbital_period_s?: number | null
  min_distance_from_arrival_ls?: number | null
  star_classes?: string[] | null
}

interface RawCrosscheck {
  atmospheres?: string[] | null
  body_types?: string[] | null
  min_gravity_g?: number | null
  max_gravity_g?: number | null
  min_temp_k?: number | null
  max_temp_k?: number | null
  min_pressure_atm?: number | null
  max_pressure_atm?: number | null
  volcanism?: RawVolcanism | null
  regions_in?: number[] | null
  regions_not_in?: number[] | null
}

interface RawSpecies {
  genus: string
  full_name: string
  codex_name_pattern?: string
  value?: number
  colony_range_m?: number
  conditions?: RawRule
  rulesets?: RawRule[]
  srvsurvey_crosscheck?: RawCrosscheck | null
  color_variants?: { determined_by?: string; variants?: Array<{ key: string; color: string }> }
  certainty?: string
  category?: string | null
  aliases?: string[]
}

interface Knowledge {
  genera: Genus[]
  species: Species[]
}

let knowledge: Knowledge | null = null

function load(): Knowledge {
  if (knowledge) return knowledge
  const rawGenera = (generaFile as unknown as { genera: Record<string, RawGenus> }).genera
  // Même ordre que l'original (tri par nom), qui départage les égalités.
  const genera: Genus[] = Object.keys(rawGenera).sort().map(name => ({
    name,
    colonyRangeM: rawGenera[name].colony_range_m ?? 0,
    codex: rawGenera[name].genus_codex ?? null,
    multipleSpeciesPerBody: rawGenera[name].multiple_species_possible_per_body === true,
  }))
  const species = (speciesFile as unknown as RawSpecies[]).map(convertSpecies)
  knowledge = { genera, species }
  return knowledge
}

export function allGenera(): Genus[] {
  return load().genera
}

export function allSpecies(): Species[] {
  return load().species
}

export function speciesInGenus(genusName: string): Species[] {
  const found = findGenus(genusName)
  if (!found) return []
  return allSpecies().filter(species => species.genus === found.name)
}

// Symboles du journal qui ne suivent pas ceux des données.
const GENUS_SYMBOL_QUIRKS: Array<[string, string]> = [
  ['$Codex_Ent_Clepeus_Genus_Name;', 'Clypeus'],
  ['$Codex_Ent_Stratum_04_Name;', 'Stratum'],
]

function sameSymbol(a: string, b: string): boolean {
  return a.trim().replace(/;+$/, '').toLowerCase() === b.trim().replace(/;+$/, '').toLowerCase()
}

function singular(name: string): string {
  return name.replace(/[sS]+$/, '')
}

// Genre par nom anglais (« Stratum », « bark mound ») ou par symbole du journal.
export function findGenus(name: string): Genus | null {
  const n = name.trim()
  const genera = allGenera()
  if (n.startsWith('$')) {
    const direct = genera.find(genus => genus.codex !== null && sameSymbol(genus.codex, n))
    if (direct) return direct
    const quirk = GENUS_SYMBOL_QUIRKS.find(([symbol]) => sameSymbol(symbol, n))
    return quirk ? findGenus(quirk[1]) : null
  }
  return genera.find(genus => genus.name.toLowerCase() === n.toLowerCase())
    ?? genera.find(genus => singular(genus.name).toLowerCase() === singular(n).toLowerCase())
    ?? null
}

// Espèce par nom anglais, alias, nom de variante (« Stratum Tectonicas - Lime ») ou symbole du journal.
export function findSpecies(name: string): Species | null {
  const n = name.trim()
  if (n.startsWith('$')) return allSpecies().find(species => sameSymbol(species.codex, n)) ?? null
  const byName = (query: string) => allSpecies().find(species =>
    species.name.toLowerCase() === query.toLowerCase() || species.aliases.some(alias => alias.toLowerCase() === query.toLowerCase())) ?? null
  const dash = n.indexOf(' - ')
  return byName(n) ?? (dash > 0 ? byName(n.slice(0, dash).trim()) : null)
}

// Régions galactiques par numéro (0 inutilisé), mêmes numéros que CodexEntry.Region.
export const REGION_NAMES: string[] = [
  '', 'Galactic Centre', 'Empyrean Straits', "Ryker's Hope", "Odin's Hold", 'Norma Arm', 'Arcadian Stream', 'Izanami',
  'Inner Orion-Perseus Conflux', 'Inner Scutum-Centaurus Arm', 'Norma Expanse', 'Trojan Belt', 'The Veils', "Newton's Vault",
  'The Conduit', 'Outer Orion-Perseus Conflux', 'Orion-Cygnus Arm', 'Temple', 'Inner Orion Spur', "Hawking's Gap",
  "Dryman's Point", 'Sagittarius-Carina Arm', 'Mare Somnia', 'Acheron', 'Formorian Frontier', 'Hieronymus Delta',
  'Outer Scutum-Centaurus Arm', 'Outer Arm', "Aquila's Halo", 'Errant Marches', 'Perseus Arm', 'Formidine Rift',
  'Vulcan Gate', 'Elysian Shore', 'Sanguineous Rim', 'Outer Orion Spur', "Achilles's Altar", 'Xibalba', "Lyra's Song",
  'Tenebrae', 'The Abyss', "Kepler's Crest", 'The Void',
]

function alnumKey(text: string): string {
  return text.toLowerCase().replace(/[^a-z0-9]/g, '')
}

// Numéro de région depuis un nom, un symbole « $Codex_RegionName_18; » ou un numéro.
export function regionId(region: string): number | null {
  const r = region.trim()
  const digits = r.startsWith('$Codex_RegionName_') ? r.slice('$Codex_RegionName_'.length).replace(/;+$/, '') : r
  if (/^\d+$/.test(digits)) {
    const id = Number(digits)
    return id >= 1 && id <= 42 ? id : null
  }
  if (alnumKey(r) === alnumKey('Galactic Center')) return 1
  for (let id = 1; id <= 42; id++) {
    if (alnumKey(REGION_NAMES[id]) === alnumKey(r)) return id
  }
  return null
}

// ---- Conversion des données brutes ----

function anyVolcanism(): VolcanismRule {
  return { kind: 'any', contains: [], equals: [], orNone: false }
}

export function emptyRuleSet(): RuleSet {
  return {
    atmospheres: null, bodyTypes: null, minGravityG: null, maxGravityG: null, minTempK: null, maxTempK: null,
    minPressureAtm: null, maxPressureAtm: null, volcanism: anyVolcanism(), regions: null, minAtmospherePct: [],
    starInSystem: null, parentStar: null, systemBodyTypes: null, nebula: null, guardian: false, tuberZones: null,
    system: null, maxOrbitalPeriodS: null, minDistanceLs: null,
  }
}

function convertVolcanism(raw: RawVolcanism | null | undefined): VolcanismRule {
  if (raw === null || raw === undefined) return anyVolcanism()
  if (typeof raw === 'string') {
    const word = raw.toLowerCase()
    if (word === 'none') return { kind: 'none', contains: [], equals: [], orNone: false }
    if (word === 'required') return { kind: 'required', contains: [], equals: [], orNone: false }
    return anyVolcanism()
  }
  if (Array.isArray(raw)) {
    const rule: VolcanismRule = { kind: 'match', contains: [], equals: [], orNone: false }
    for (const entry of raw) {
      const item = entry.toLowerCase()
      if (item === 'none') rule.orNone = true
      else if (item.startsWith('=')) rule.equals.push(item.slice(1))
      else rule.contains.push(item)
    }
    return rule
  }
  return {
    kind: 'match',
    contains: (raw.contains_any ?? []).map(item => item.toLowerCase()),
    equals: (raw.equals_any ?? []).map(item => item.toLowerCase()),
    orNone: false,
  }
}

function convertStars(list: RawStar[] | null | undefined): StarRequirement[] | null {
  if (!list) return null
  return list.map(star => typeof star === 'string'
    ? { starClass: star, luminosity: null }
    : { starClass: star[0], luminosity: star[1] ?? null })
}

function convertRule(raw: RawRule): RuleSet {
  // Classes d'étoiles de l'enveloppe (« B IV ») : valent pour n'importe quelle étoile du système.
  const envelopeStars: StarRequirement[] | null = raw.star_classes
    ? raw.star_classes.map(text => {
      const space = text.indexOf(' ')
      return space > 0 ? { starClass: text.slice(0, space), luminosity: text.slice(space + 1) } : { starClass: text, luminosity: null }
    })
    : null
  const regions: RegionRule | null = raw.region_ids && (raw.region_ids.in || raw.region_ids.not_in)
    ? { inside: raw.region_ids.in ?? null, outside: raw.region_ids.not_in ?? null }
    : null
  const minAtmospherePct: AtmosphereShare[] = Object.keys(raw.min_atmosphere_component_pct ?? {}).sort()
    .map(gas => ({ gas, percent: (raw.min_atmosphere_component_pct ?? {})[gas] }))
  return {
    atmospheres: raw.atmospheres ?? null,
    bodyTypes: raw.body_types ?? null,
    minGravityG: raw.min_gravity_g ?? null,
    maxGravityG: raw.max_gravity_g ?? null,
    minTempK: raw.min_temp_k ?? null,
    maxTempK: raw.max_temp_k ?? null,
    minPressureAtm: raw.min_pressure_atm ?? null,
    maxPressureAtm: raw.max_pressure_atm ?? null,
    volcanism: convertVolcanism(raw.volcanism),
    regions,
    minAtmospherePct,
    starInSystem: convertStars(raw.star_anywhere_in_system) ?? envelopeStars,
    parentStar: convertStars(raw.parent_or_primary_star),
    systemBodyTypes: raw.system_has_body_type ?? null,
    nebula: raw.nebula ?? null,
    guardian: raw.near_guardian_ruins === true,
    tuberZones: raw.tuber_zones ?? null,
    system: raw.system ?? null,
    maxOrbitalPeriodS: raw.max_orbital_period_s ?? null,
    minDistanceLs: raw.min_distance_from_arrival_ls ?? null,
  }
}

function convertCrosscheck(raw: RawCrosscheck): RuleSet {
  // Noms de volcanisme exacts, sans le suffixe « volcanism » ; « any » = non vérifié.
  let volcanism = anyVolcanism()
  if (Array.isArray(raw.volcanism) && !raw.volcanism.some(name => name.toLowerCase() === 'any')) {
    const names = raw.volcanism
    volcanism = {
      kind: 'match',
      contains: [],
      equals: names.filter(name => name.toLowerCase() !== 'none')
        .map(name => `${name.toLowerCase().replace('methanemagma', 'methane magma')} volcanism`),
      orNone: names.some(name => name.toLowerCase() === 'none'),
    }
  }
  const regions: RegionRule | null = raw.regions_in || raw.regions_not_in
    ? { inside: raw.regions_in ?? null, outside: raw.regions_not_in ?? null }
    : null
  return {
    ...emptyRuleSet(),
    atmospheres: raw.atmospheres ?? null,
    bodyTypes: raw.body_types ?? null,
    minGravityG: raw.min_gravity_g ?? null,
    maxGravityG: raw.max_gravity_g ?? null,
    minTempK: raw.min_temp_k ?? null,
    maxTempK: raw.max_temp_k ?? null,
    minPressureAtm: raw.min_pressure_atm ?? null,
    maxPressureAtm: raw.max_pressure_atm ?? null,
    volcanism,
    regions,
  }
}

// Les jeux de règles laissent ouvertes des contraintes que l'enveloppe fixe : on les complète depuis l'enveloppe.
// Une limite numérique n'est complétée que si aucun jeu de règles de l'espèce ne la fixe.
function fillOpenConstraints(rulesets: RuleSet[], envelope: RuleSet): void {
  const noneHas = (test: (rule: RuleSet) => boolean) => !rulesets.some(test)
  const fillMinG = noneHas(rule => rule.minGravityG !== null)
  const fillMaxG = noneHas(rule => rule.maxGravityG !== null)
  const fillMinT = noneHas(rule => rule.minTempK !== null)
  const fillMaxT = noneHas(rule => rule.maxTempK !== null)
  const fillMinP = noneHas(rule => rule.minPressureAtm !== null)
  const fillMaxP = noneHas(rule => rule.maxPressureAtm !== null)
  const fillRegions = noneHas(rule => rule.regions !== null)
  const fillVolcanism = noneHas(rule => rule.volcanism.kind !== 'any')
  for (const rule of rulesets) {
    if (rule.atmospheres === null) rule.atmospheres = envelope.atmospheres
    if (rule.bodyTypes === null) rule.bodyTypes = envelope.bodyTypes
    if (fillMinG && rule.minGravityG === null) rule.minGravityG = envelope.minGravityG
    if (fillMaxG && rule.maxGravityG === null) rule.maxGravityG = envelope.maxGravityG
    if (fillMinT && rule.minTempK === null) rule.minTempK = envelope.minTempK
    if (fillMaxT && rule.maxTempK === null) rule.maxTempK = envelope.maxTempK
    if (fillMinP && rule.minPressureAtm === null) rule.minPressureAtm = envelope.minPressureAtm
    if (fillMaxP && rule.maxPressureAtm === null) rule.maxPressureAtm = envelope.maxPressureAtm
    if (fillRegions && rule.regions === null) rule.regions = envelope.regions
    if (fillVolcanism && rule.volcanism.kind === 'any') rule.volcanism = envelope.volcanism
  }
}

function convertSpecies(raw: RawSpecies): Species {
  const envelope = convertRule(raw.conditions ?? {})
  const rulesets = (raw.rulesets ?? []).map(convertRule)
  fillOpenConstraints(rulesets, envelope)
  const basis = raw.color_variants?.determined_by
  const colourBasis: ColourBasis = basis === 'star' ? 'star' : basis === 'element' ? 'element' : 'none'
  const certaintyText = (raw.certainty ?? '').toLowerCase()
  const certainty: Certainty = certaintyText === 'high' ? 'high' : certaintyText === 'medium' ? 'medium' : 'low'
  return {
    genus: raw.genus,
    name: raw.full_name,
    value: raw.value ?? 0,
    codex: raw.codex_name_pattern ?? '',
    colonyRangeM: raw.colony_range_m ?? 0,
    certainty,
    thargoid: (raw.category ?? '').includes('thargoid'),
    rulesets,
    crosscheck: raw.srvsurvey_crosscheck ? convertCrosscheck(raw.srvsurvey_crosscheck) : null,
    colourBasis,
    variants: (raw.color_variants?.variants ?? []).map(variant => ({ key: variant.key, colour: variant.color })),
    aliases: raw.aliases ?? [],
  }
}

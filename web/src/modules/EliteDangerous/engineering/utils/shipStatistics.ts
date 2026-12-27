import type { ByDamageType, ShipStatistics } from '../types/outfitting.types'

// better : la nouvelle valeur est meilleure que celle du vaisseau comparé.
export interface StatisticChange {
  text: string
  better: boolean
}

export interface StatisticRow {
  label: string
  value: string
  alert?: boolean
  change?: StatisticChange | null
  // Ligne montrée seulement avec les détails.
  detail?: boolean
}

export interface StatisticGroup {
  title: string
  icon: string
  rows: StatisticRow[]
}

export function formatNumber(value: number, digits = 0): string {
  return value.toLocaleString('fr-FR', { minimumFractionDigits: digits, maximumFractionDigits: digits })
}

export function formatDuration(seconds: number): string {
  if (seconds < 60) return `${formatNumber(seconds)} s`
  return `${Math.floor(seconds / 60)} min ${String(Math.floor(seconds % 60)).padStart(2, '0')}`
}

// Valeur avec un seul chiffre, comparable à celle d'un autre vaisseau.
interface Measure {
  label: string
  read: (statistics: ShipStatistics) => number | null
  format: (value: number) => string
  unit: string
  lessIsBetter?: boolean
  // Texte quand la valeur n'existe pas ; absent : la ligne disparaît.
  missing?: string
  // L'absence de valeur est le meilleur cas (un tir sans limite).
  missingIsBest?: boolean
  // Ligne montrée seulement si la valeur n'est pas nulle, ici ou sur le vaisseau comparé.
  optional?: boolean
  alert?: (statistics: ShipStatistics) => boolean
  detail?: boolean
}

// present : le vaisseau a de quoi remplir le groupe ; absent : toujours.
interface MeasureGroup {
  title: string
  icon: string
  present?: (statistics: ShipStatistics) => boolean
  measures: Measure[]
}

const whole = (value: number) => formatNumber(value)
const oneDigit = (value: number) => formatNumber(value, 1)
const twoDigits = (value: number) => formatNumber(value, 2)
const percent = (value: number) => formatNumber(value * 100)

// Écart trop petit pour se lire une fois arrondi : null.
function changeOf(measure: Measure, value: number, before: number): StatisticChange | null {
  const text = measure.format(Math.abs(value - before))
  if (text === measure.format(0)) return null
  const higher = value > before
  return { text: `${higher ? '+' : '−'}${text}`, better: higher !== Boolean(measure.lessIsBetter) }
}

function measuredRows(measures: Measure[], statistics: ShipStatistics, baseline: ShipStatistics | null): StatisticRow[] {
  return measures.flatMap((measure) => {
    const value = measure.read(statistics)
    const alert = measure.alert?.(statistics)
    const before = baseline ? measure.read(baseline) : null
    if (measure.optional && !value && !before) return []
    if (value === null) return measure.missing ? [{ label: measure.label, value: measure.missing, alert, detail: measure.detail }] : []
    return [{
      label: measure.label,
      value: `${measure.format(value)}${measure.unit}`,
      alert,
      detail: measure.detail,
      change: before === null ? null : changeOf(measure, value, before),
    }]
  })
}

function damageMeasures(prefix: string, read: (statistics: ShipStatistics) => ByDamageType, format: (value: number) => string, unit: string): Measure[] {
  return [
    { label: `${prefix} aux dégâts cinétiques`, read: statistics => read(statistics).kinetic, format, unit, detail: true },
    { label: `${prefix} aux dégâts thermiques`, read: statistics => read(statistics).thermal, format, unit, detail: true },
    { label: `${prefix} aux dégâts explosifs`, read: statistics => read(statistics).explosive, format, unit, detail: true },
  ]
}

// Fiche d'un vaisseau, dans l'ordre d'affichage.
const MEASURE_GROUPS: MeasureGroup[] = [
  {
    title: 'Saut',
    icon: 'mdi-star-shooting-outline',
    measures: [
      { label: 'Maximum', read: ({ jump }) => jump.max, format: twoDigits, unit: ' al' },
      { label: 'Réservoir plein', read: ({ jump }) => jump.fullTank, format: twoDigits, unit: ' al' },
      { label: 'Soute pleine', read: ({ jump }) => jump.laden, format: twoDigits, unit: ' al' },
      { label: 'Autonomie à vide', read: ({ jump }) => jump.rangeUnladen, format: whole, unit: ' al' },
      { label: 'Autonomie en charge', read: ({ jump }) => jump.rangeLaden, format: whole, unit: ' al' },
    ],
  },
  {
    title: 'Vol',
    icon: 'mdi-speedometer',
    measures: [
      { label: 'Vitesse', read: ({ motion: { speed } }) => speed, format: whole, unit: ' m/s', alert: ({ motion: { speed } }) => speed === 0 },
      { label: 'Boost', read: ({ motion: { boost } }) => boost, format: whole, unit: ' m/s', missing: 'impossible', alert: ({ motion: { boost } }) => boost === null },
      { label: 'Tangage', read: ({ motion: { pitch } }) => pitch, format: whole, unit: ' °/s' },
      { label: 'Roulis', read: ({ motion: { roll } }) => roll, format: whole, unit: ' °/s' },
      { label: 'Lacet', read: ({ motion: { yaw } }) => yaw, format: whole, unit: ' °/s' },
    ],
  },
  {
    title: 'Énergie',
    icon: 'mdi-lightning-bolt-outline',
    measures: [
      { label: 'Générateur', read: ({ power: { available } }) => available, format: twoDigits, unit: ' MW' },
      { label: 'Armes rentrées', read: ({ power: { retracted } }) => retracted, format: twoDigits, unit: ' MW', lessIsBetter: true, alert: ({ power }) => power.retracted > power.available },
      { label: 'Armes sorties', read: ({ power: { deployed } }) => deployed, format: twoDigits, unit: ' MW', lessIsBetter: true, alert: ({ power }) => power.deployed > power.available },
    ],
  },
  {
    title: 'Bouclier',
    icon: 'mdi-shield-half-full',
    present: ({ shield }) => shield.strength > 0,
    measures: [
      { label: 'Puissance', read: ({ shield }) => shield.strength, format: whole, unit: ' MJ' },
      ...damageMeasures('Résistance', ({ shield }) => shield.resistances, percent, ' %'),
      ...damageMeasures('Face', ({ shield }) => shield.effective, whole, ' MJ'),
      { label: 'Cellules', read: ({ shield }) => shield.cells, format: whole, unit: ' MJ', optional: true },
      { label: 'Recharge de moitié', read: ({ shield }) => shield.recharge, format: formatDuration, unit: '', lessIsBetter: true },
      { label: 'Remise en ligne', read: ({ shield }) => shield.recover, format: formatDuration, unit: '', lessIsBetter: true },
    ],
  },
  {
    title: 'Coque',
    icon: 'mdi-shield-outline',
    measures: [
      { label: 'Intégrité', read: ship => ship.hull.armour, format: whole, unit: '' },
      { label: 'Dureté', read: ship => ship.hull.hardness, format: whole, unit: '' },
      ...damageMeasures('Résistance', ship => ship.hull.resistances, percent, ' %'),
      { label: 'Résistance aux dégâts caustiques', read: ship => ship.hull.causticResistance, format: percent, unit: ' %', detail: true },
      ...damageMeasures('Face', ship => ship.hull.effective, whole, ''),
      { label: 'Protection des modules', read: ship => ship.hull.moduleProtection, format: percent, unit: ' %', optional: true, detail: true },
      { label: 'Blindage des modules', read: ship => ship.hull.moduleArmour, format: whole, unit: '', optional: true, detail: true },
    ],
  },
  {
    title: 'Armes',
    icon: 'mdi-crosshairs',
    present: ({ weapons }) => weapons.lines.length > 0,
    measures: [
      { label: 'Dégâts par seconde', read: ({ weapons }) => weapons.damage, format: oneDigit, unit: '' },
      { label: 'Avec rechargements', read: ({ weapons }) => weapons.sustainedDamage, format: oneDigit, unit: '' },
      { label: 'dont cinétique', read: ({ weapons }) => weapons.sustainedByType.kinetic, format: oneDigit, unit: '', optional: true, detail: true },
      { label: 'dont thermique', read: ({ weapons }) => weapons.sustainedByType.thermal, format: oneDigit, unit: '', optional: true, detail: true },
      { label: 'dont explosif', read: ({ weapons }) => weapons.sustainedByType.explosive, format: oneDigit, unit: '', optional: true, detail: true },
      { label: 'dont absolu', read: ({ weapons }) => weapons.sustainedByType.absolute, format: oneDigit, unit: '', optional: true, detail: true },
      { label: 'Énergie', read: ({ weapons }) => weapons.energy, format: oneDigit, unit: ' MJ/s', lessIsBetter: true },
      { label: 'Chaleur', read: ({ weapons }) => weapons.heat, format: oneDigit, unit: ' /s', lessIsBetter: true },
      { label: 'Tir continu', read: ({ weapons }) => weapons.capacitorSeconds, format: formatDuration, unit: '', missing: 'sans limite', missingIsBest: true },
    ],
  },
  {
    title: 'Masse et prix',
    icon: 'mdi-weight',
    measures: [
      { label: 'À vide', read: ({ mass }) => mass.unladen, format: oneDigit, unit: ' t', lessIsBetter: true },
      { label: 'En charge', read: ({ mass }) => mass.laden, format: oneDigit, unit: ' t', lessIsBetter: true },
      { label: 'Carburant', read: ({ mass }) => mass.fuel, format: whole, unit: ' t' },
      { label: 'Soute', read: ({ mass }) => mass.cargo, format: whole, unit: ' t' },
      { label: 'Passagers', read: ({ mass }) => mass.passengers, format: whole, unit: '', optional: true },
      { label: 'Prix neuf', read: ({ price }) => price, format: whole, unit: ' CR', lessIsBetter: true },
    ],
  },
]

// Groupes qui concernent au moins un des vaisseaux.
const groupsOf = (ships: ShipStatistics[]) => MEASURE_GROUPS.filter(({ present }) => !present || ships.some(present))

// baseline : vaisseau auquel chaque valeur est comparée.
// Un groupe sans objet (pas d'arme, pas de bouclier) est absent, sauf si le vaisseau comparé en a : la perte doit se voir.
export function statisticGroups(statistics: ShipStatistics, baseline: ShipStatistics | null = null): StatisticGroup[] {
  return groupsOf(baseline ? [statistics, baseline] : [statistics])
    .map(({ title, icon, measures }) => ({ title, icon, rows: measuredRows(measures, statistics, baseline) }))
}

// change : écart avec le premier vaisseau ; best : meilleure valeur de la ligne.
export interface ComparedValue {
  value: string
  alert?: boolean
  change: StatisticChange | null
  best: boolean
}

export interface ComparedRow {
  label: string
  detail?: boolean
  same: boolean
  values: ComparedValue[]
}

export interface ComparedGroup {
  title: string
  icon: string
  rows: ComparedRow[]
}

function comparedRow(measure: Measure, ships: ShipStatistics[]): ComparedRow[] {
  const read = ships.map(measure.read)
  if (measure.optional ? read.every(value => !value) : !measure.missing && read.every(value => value === null)) return []
  const texts = read.map(value => value === null ? measure.missing ?? '—' : `${measure.format(value)}${measure.unit}`)
  const same = texts.every(text => text === texts[0])
  const known = read.filter((value): value is number => value !== null)
  const best = measure.missingIsBest && known.length < read.length ? null : measure.lessIsBetter ? Math.min(...known) : Math.max(...known)
  const bestText = texts[read.indexOf(best)]
  return [{
    label: measure.label,
    detail: measure.detail,
    same,
    values: read.map((value, index) => ({
      value: texts[index],
      alert: measure.alert?.(ships[index]),
      change: index === 0 || value === null || read[0] === null ? null : changeOf(measure, value, read[0]),
      best: !same && texts[index] === bestText,
    })),
  }]
}

// Plusieurs vaisseaux ligne à ligne ; le premier sert de référence aux écarts.
export function comparisonGroups(ships: ShipStatistics[]): ComparedGroup[] {
  return groupsOf(ships).map(({ title, icon, measures }) => ({ title, icon, rows: measures.flatMap(measure => comparedRow(measure, ships)) }))
}

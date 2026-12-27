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
  // Ligne montrée seulement si la valeur n'est pas nulle, ici ou sur le vaisseau comparé.
  optional?: boolean
  alert?: boolean
  detail?: boolean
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
    const before = baseline ? measure.read(baseline) : null
    if (measure.optional && !value && !before) return []
    if (value === null) return measure.missing ? [{ label: measure.label, value: measure.missing, alert: measure.alert, detail: measure.detail }] : []
    return [{
      label: measure.label,
      value: `${measure.format(value)}${measure.unit}`,
      alert: measure.alert,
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

// Fiche d'un vaisseau, dans l'ordre d'affichage ; baseline : vaisseau auquel chaque valeur est comparée.
// Un groupe sans objet (pas d'arme, pas de bouclier) est absent, sauf si le vaisseau comparé en a : la perte doit se voir.
export function statisticGroups(statistics: ShipStatistics, baseline: ShipStatistics | null = null): StatisticGroup[] {
  const { motion, power, hull } = statistics
  const rows = (measures: Measure[]) => measuredRows(measures, statistics, baseline)
  const groups: StatisticGroup[] = [
    {
      title: 'Saut',
      icon: 'mdi-star-shooting-outline',
      rows: rows([
        { label: 'Maximum', read: ({ jump }) => jump.max, format: twoDigits, unit: ' al' },
        { label: 'Réservoir plein', read: ({ jump }) => jump.fullTank, format: twoDigits, unit: ' al' },
        { label: 'Soute pleine', read: ({ jump }) => jump.laden, format: twoDigits, unit: ' al' },
        { label: 'Autonomie à vide', read: ({ jump }) => jump.rangeUnladen, format: whole, unit: ' al' },
        { label: 'Autonomie en charge', read: ({ jump }) => jump.rangeLaden, format: whole, unit: ' al' },
      ]),
    },
    {
      title: 'Vol',
      icon: 'mdi-speedometer',
      rows: rows([
        { label: 'Vitesse', read: ({ motion: { speed } }) => speed, format: whole, unit: ' m/s', alert: motion.speed === 0 },
        { label: 'Boost', read: ({ motion: { boost } }) => boost, format: whole, unit: ' m/s', missing: 'impossible', alert: motion.boost === null },
        { label: 'Tangage', read: ({ motion: { pitch } }) => pitch, format: whole, unit: ' °/s' },
        { label: 'Roulis', read: ({ motion: { roll } }) => roll, format: whole, unit: ' °/s' },
        { label: 'Lacet', read: ({ motion: { yaw } }) => yaw, format: whole, unit: ' °/s' },
      ]),
    },
    {
      title: 'Énergie',
      icon: 'mdi-lightning-bolt-outline',
      rows: rows([
        { label: 'Générateur', read: ({ power: { available } }) => available, format: twoDigits, unit: ' MW' },
        { label: 'Armes rentrées', read: ({ power: { retracted } }) => retracted, format: twoDigits, unit: ' MW', lessIsBetter: true, alert: power.retracted > power.available },
        { label: 'Armes sorties', read: ({ power: { deployed } }) => deployed, format: twoDigits, unit: ' MW', lessIsBetter: true, alert: power.deployed > power.available },
      ]),
    },
  ]

  if (statistics.shield.strength > 0 || (baseline && baseline.shield.strength > 0)) {
    groups.push({
      title: 'Bouclier',
      icon: 'mdi-shield-half-full',
      rows: rows([
        { label: 'Puissance', read: ({ shield }) => shield.strength, format: whole, unit: ' MJ' },
        ...damageMeasures('Résistance', ({ shield }) => shield.resistances, percent, ' %'),
        ...damageMeasures('Face', ({ shield }) => shield.effective, whole, ' MJ'),
        { label: 'Cellules', read: ({ shield }) => shield.cells, format: whole, unit: ' MJ', optional: true },
        { label: 'Recharge de moitié', read: ({ shield }) => shield.recharge, format: formatDuration, unit: '', lessIsBetter: true },
        { label: 'Remise en ligne', read: ({ shield }) => shield.recover, format: formatDuration, unit: '', lessIsBetter: true },
      ]),
    })
  }

  groups.push({
    title: 'Coque',
    icon: 'mdi-shield-outline',
    rows: [
      ...rows([
        { label: 'Intégrité', read: ship => ship.hull.armour, format: whole, unit: '' },
        { label: 'Dureté', read: ship => ship.hull.hardness, format: whole, unit: '' },
        ...damageMeasures('Résistance', ship => ship.hull.resistances, percent, ' %'),
        { label: 'Résistance aux dégâts caustiques', read: ship => ship.hull.causticResistance, format: percent, unit: ' %', detail: true },
        ...damageMeasures('Face', ship => ship.hull.effective, whole, ''),
      ]),
      ...(hull.moduleArmour > 0
        ? [{ label: 'Protection des modules', value: `${percent(hull.moduleProtection)} %, ${whole(hull.moduleArmour)} pts`, detail: true }]
        : []),
    ],
  })

  if (statistics.weapons.lines.length > 0 || (baseline && baseline.weapons.lines.length > 0)) {
    groups.push({
      title: 'Armes',
      icon: 'mdi-crosshairs',
      rows: rows([
        { label: 'Dégâts par seconde', read: ({ weapons }) => weapons.damage, format: oneDigit, unit: '' },
        { label: 'Avec rechargements', read: ({ weapons }) => weapons.sustainedDamage, format: oneDigit, unit: '' },
        { label: 'dont cinétique', read: ({ weapons }) => weapons.sustainedByType.kinetic, format: oneDigit, unit: '', optional: true, detail: true },
        { label: 'dont thermique', read: ({ weapons }) => weapons.sustainedByType.thermal, format: oneDigit, unit: '', optional: true, detail: true },
        { label: 'dont explosif', read: ({ weapons }) => weapons.sustainedByType.explosive, format: oneDigit, unit: '', optional: true, detail: true },
        { label: 'dont absolu', read: ({ weapons }) => weapons.sustainedByType.absolute, format: oneDigit, unit: '', optional: true, detail: true },
        { label: 'Énergie', read: ({ weapons }) => weapons.energy, format: oneDigit, unit: ' MJ/s', lessIsBetter: true },
        { label: 'Chaleur', read: ({ weapons }) => weapons.heat, format: oneDigit, unit: ' /s', lessIsBetter: true },
        { label: 'Tir continu', read: ({ weapons }) => weapons.capacitorSeconds, format: formatDuration, unit: '', missing: 'sans limite' },
      ]),
    })
  }

  groups.push({
    title: 'Masse et prix',
    icon: 'mdi-weight',
    rows: rows([
      { label: 'À vide', read: ({ mass }) => mass.unladen, format: oneDigit, unit: ' t', lessIsBetter: true },
      { label: 'En charge', read: ({ mass }) => mass.laden, format: oneDigit, unit: ' t', lessIsBetter: true },
      { label: 'Carburant', read: ({ mass }) => mass.fuel, format: whole, unit: ' t' },
      { label: 'Soute', read: ({ mass }) => mass.cargo, format: whole, unit: ' t' },
      { label: 'Passagers', read: ({ mass }) => mass.passengers, format: whole, unit: '', optional: true },
      { label: 'Prix neuf', read: ({ price }) => price, format: whole, unit: ' CR', lessIsBetter: true },
    ]),
  })
  return groups
}

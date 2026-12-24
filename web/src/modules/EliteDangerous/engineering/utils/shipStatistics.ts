import type { ByDamageType, ShipStatistics } from '../types/outfitting.types'

export interface StatisticRow {
  label: string
  value: string
  alert?: boolean
}

export interface StatisticGroup {
  title: string
  icon: string
  rows: StatisticRow[]
}

export function formatNumber(value: number, digits = 0): string {
  return value.toLocaleString('fr-FR', { minimumFractionDigits: digits, maximumFractionDigits: digits })
}

const percent = (value: number) => `${formatNumber(value * 100)} %`

export function formatDuration(seconds: number): string {
  if (seconds < 60) return `${formatNumber(seconds)} s`
  return `${Math.floor(seconds / 60)} min ${String(Math.floor(seconds % 60)).padStart(2, '0')}`
}

function damageRows(prefix: string, values: ByDamageType, format: (value: number) => string): StatisticRow[] {
  return [
    { label: `${prefix} aux dégâts cinétiques`, value: format(values.kinetic) },
    { label: `${prefix} aux dégâts thermiques`, value: format(values.thermal) },
    { label: `${prefix} aux dégâts explosifs`, value: format(values.explosive) },
  ]
}

// Fiche d'un vaisseau, dans l'ordre d'affichage. Les groupes sans objet (pas d'arme, pas de bouclier) sont absents.
export function statisticGroups(statistics: ShipStatistics): StatisticGroup[] {
  const { mass, jump, motion, power, shield, hull, weapons } = statistics
  const groups: StatisticGroup[] = [
    {
      title: 'Saut',
      icon: 'mdi-star-shooting-outline',
      rows: [
        { label: 'Maximum', value: `${formatNumber(jump.max, 2)} al` },
        { label: 'Réservoir plein', value: `${formatNumber(jump.fullTank, 2)} al` },
        { label: 'Soute pleine', value: `${formatNumber(jump.laden, 2)} al` },
        { label: 'Autonomie à vide', value: `${formatNumber(jump.rangeUnladen)} al` },
        { label: 'Autonomie en charge', value: `${formatNumber(jump.rangeLaden)} al` },
      ],
    },
    {
      title: 'Vol',
      icon: 'mdi-speedometer',
      rows: [
        { label: 'Vitesse', value: `${formatNumber(motion.speed)} m/s`, alert: motion.speed === 0 },
        { label: 'Boost', value: motion.boost === null ? 'impossible' : `${formatNumber(motion.boost)} m/s`, alert: motion.boost === null },
        { label: 'Tangage, roulis, lacet', value: `${formatNumber(motion.pitch)} / ${formatNumber(motion.roll)} / ${formatNumber(motion.yaw)} °/s` },
      ],
    },
    {
      title: 'Énergie',
      icon: 'mdi-lightning-bolt-outline',
      rows: [
        { label: 'Générateur', value: `${formatNumber(power.available, 2)} MW` },
        { label: 'Armes rentrées', value: `${formatNumber(power.retracted, 2)} MW`, alert: power.retracted > power.available },
        { label: 'Armes sorties', value: `${formatNumber(power.deployed, 2)} MW`, alert: power.deployed > power.available },
      ],
    },
  ]

  if (shield.strength > 0) {
    groups.push({
      title: 'Bouclier',
      icon: 'mdi-shield-half-full',
      rows: [
        { label: 'Puissance', value: `${formatNumber(shield.strength)} MJ` },
        ...damageRows('Résistance', shield.resistances, percent),
        ...damageRows('Face', shield.effective, value => `${formatNumber(value)} MJ`),
        ...(shield.cells > 0 ? [{ label: 'Cellules', value: `${formatNumber(shield.cells)} MJ` }] : []),
        ...(shield.recharge === null ? [] : [{ label: 'Recharge de moitié', value: formatDuration(shield.recharge) }]),
        ...(shield.recover === null ? [] : [{ label: 'Retour après effondrement', value: formatDuration(shield.recover) }]),
      ],
    })
  }

  groups.push({
    title: 'Coque',
    icon: 'mdi-shield-outline',
    rows: [
      { label: 'Intégrité', value: formatNumber(hull.armour) },
      { label: 'Dureté', value: formatNumber(hull.hardness) },
      ...damageRows('Résistance', hull.resistances, percent),
      { label: 'Résistance aux dégâts caustiques', value: percent(hull.causticResistance) },
      ...damageRows('Face', hull.effective, value => formatNumber(value)),
      ...(hull.moduleArmour > 0
        ? [{ label: 'Protection des modules', value: `${percent(hull.moduleProtection)}, ${formatNumber(hull.moduleArmour)} pts` }]
        : []),
    ],
  })

  if (weapons.lines.length > 0) {
    const { sustainedByType: shares } = weapons
    groups.push({
      title: 'Armes',
      icon: 'mdi-crosshairs',
      rows: [
        { label: 'Dégâts par seconde', value: formatNumber(weapons.damage, 1) },
        { label: 'Avec rechargements', value: formatNumber(weapons.sustainedDamage, 1) },
        ...[
          { label: 'dont cinétique', share: shares.kinetic },
          { label: 'dont thermique', share: shares.thermal },
          { label: 'dont explosif', share: shares.explosive },
          { label: 'dont absolu', share: shares.absolute },
        ].filter(entry => entry.share > 0).map(entry => ({ label: entry.label, value: formatNumber(entry.share, 1) })),
        { label: 'Énergie', value: `${formatNumber(weapons.energy, 1)} MJ/s` },
        { label: 'Chaleur', value: `${formatNumber(weapons.heat, 1)} /s` },
        { label: 'Tir continu', value: weapons.capacitorSeconds === null ? 'sans limite' : formatDuration(weapons.capacitorSeconds) },
      ],
    })
  }

  groups.push({
    title: 'Masse et prix',
    icon: 'mdi-weight',
    rows: [
      { label: 'À vide', value: `${formatNumber(mass.unladen, 1)} t` },
      { label: 'En charge', value: `${formatNumber(mass.laden, 1)} t` },
      { label: 'Carburant', value: `${formatNumber(mass.fuel)} t` },
      { label: 'Soute', value: `${formatNumber(mass.cargo)} t` },
      ...(mass.passengers > 0 ? [{ label: 'Passagers', value: formatNumber(mass.passengers) }] : []),
      { label: 'Prix neuf', value: `${formatNumber(statistics.price)} CR` },
    ],
  })
  return groups
}

import { describe, expect, it } from 'vitest'
import type { ShipStatistics } from '../types/outfitting.types'
import { statisticGroups } from './shipStatistics'

const none = { kinetic: 0, thermal: 0, explosive: 0 }
const ship: ShipStatistics = {
  price: 1000,
  mass: { hull: 100, unladen: 200, laden: 220, fuel: 4, reserveFuel: 1, cargo: 16, passengers: 0 },
  jump: { max: 93.53, fullTank: 85, laden: 84, rangeUnladen: 1694, rangeLaden: 1675 },
  motion: { speed: 297, boost: 410, pitch: 42, roll: 106, yaw: 19 },
  power: { available: 20, retracted: 10, deployed: 11 },
  shield: { strength: 300, resistances: none, effective: none, cells: 0, recover: 45, recharge: 120 },
  hull: { armour: 621, hardness: 60, resistances: none, causticResistance: 0, effective: none, moduleArmour: 0, moduleProtection: 0 },
  weapons: { damage: 0, sustainedDamage: 0, sustainedByType: { ...none, absolute: 0 }, energy: 0, heat: 0, capacitorSeconds: null, lines: [] },
}

function row(changed: ShipStatistics, title: string, label: string) {
  return statisticGroups(changed, ship).find(group => group.title === title)?.rows.find(candidate => candidate.label === label)
}

describe('écart avec le vaisseau comparé', () => {
  it('dit ce qui est gagné ou perdu', () => {
    expect(row({ ...ship, jump: { ...ship.jump, max: 92.8 } }, 'Saut', 'Maximum')?.change).toEqual({ text: '−0,73', better: false })
    expect(row({ ...ship, mass: { ...ship.mass, cargo: 80 } }, 'Masse et prix', 'Soute')?.change).toEqual({ text: '+64', better: true })
  })

  it('compte une hausse de masse ou de consommation comme une perte', () => {
    expect(row({ ...ship, mass: { ...ship.mass, unladen: 210 } }, 'Masse et prix', 'À vide')?.change).toEqual({ text: '+10,0', better: false })
    expect(row({ ...ship, power: { ...ship.power, retracted: 9 } }, 'Énergie', 'Armes rentrées')?.change).toEqual({ text: '−1,00', better: true })
  })

  it('ne montre rien pour une valeur identique ou un écart invisible', () => {
    const rows = statisticGroups({ ...ship, jump: { ...ship.jump, max: 93.531 } }, ship).flatMap(group => group.rows)
    expect(rows.filter(candidate => candidate.change)).toEqual([])
    expect(statisticGroups(ship).flatMap(group => group.rows).filter(candidate => candidate.change)).toEqual([])
  })

  it('garde le bouclier perdu', () => {
    const bare = { ...ship, shield: { ...ship.shield, strength: 0, recover: null, recharge: null } }
    expect(row(bare, 'Bouclier', 'Puissance')).toMatchObject({ value: '0 MJ', change: { text: '−300', better: false } })
    expect(statisticGroups(bare).some(group => group.title === 'Bouclier')).toBe(false)
  })
})

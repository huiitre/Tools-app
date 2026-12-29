import { describe, expect, it } from 'vitest'
import type { Mission } from '../types/missions.types'
import { recordKill } from './killObjective'

const PIRATES = 'Rikba Atius Blue Hand Gang'
const mission = (id: number, changes: Partial<Mission> = {}): Mission => ({
  id, title: '', faction: null, destination: null, expiresAt: null, reward: null, targets: null, cargo: null, readyToTurnIn: false, ...changes,
})
const massacre = (id: number, faction: string, needed: number, destroyed: number | null = 0) =>
  mission(id, { faction, targets: { faction: PIRATES, needed, destroyed } })
const kills = (missions: Mission[], count: number) => Array.from({ length: count }).reduce<Mission[]>(list => recordKill(list, PIRATES), missions)
const destroyed = (missions: Mission[]) => missions.map(item => item.targets?.destroyed)

describe('cibles à abattre', () => {
  it('compte une cible une fois par donneur, sur sa plus ancienne mission inachevée', () => {
    const missions = [massacre(1, 'ACE', 20), massacre(2, 'San Xiang', 2), massacre(3, 'San Xiang', 20)]
    expect(destroyed(kills(missions, 2))).toEqual([2, 2, 0])
    expect(destroyed(kills(missions, 5))).toEqual([5, 2, 3])
    expect(destroyed(kills(missions, 40))).toEqual([20, 2, 20])
    expect(destroyed(recordKill(missions, 'Une autre faction'))).toEqual([0, 0, 0])
  })

  it('ne compte pas les cibles sans prime', () => {
    expect(destroyed(kills([massacre(1, 'ACE', 2, null)], 3))).toEqual([null])
  })
})

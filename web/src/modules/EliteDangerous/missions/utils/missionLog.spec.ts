import { describe, expect, it } from 'vitest'
import type { Mission } from '../types/missions.types'
import { acceptMission, checkMissions, endMission, recordKill, redirectMission } from './missionLog'

const PIRATES = 'Rikba Atius Blue Hand Gang'
const mission = (id: number, changes: Partial<Mission> = {}): Mission => ({
  id, title: `Mission ${id}`, faction: 'San Xiang Monarchy', destination: { system: 'Rikba Atius', station: null },
  expiresAt: null, reward: null, targets: null, readyToTurnIn: false, ...changes,
})
const massacre = (id: number, faction: string, needed: number, destroyed: number | null = 0) =>
  mission(id, { faction, targets: { faction: PIRATES, needed, destroyed } })
const kills = (missions: Mission[], count: number) => Array.from({ length: count }).reduce<Mission[]>(list => recordKill(list, PIRATES), missions)
const destroyed = (missions: Mission[]) => missions.map(item => item.targets?.destroyed)

describe('missions en cours', () => {
  it("suit une mission de l'acceptation à la fin", () => {
    let missions = acceptMission(acceptMission([], mission(1)), mission(2))
    missions = redirectMission(missions, 1, { system: 'Yoru', station: 'Caidin Reach' })
    expect(missions[0]).toMatchObject({ readyToTurnIn: true, destination: { system: 'Yoru', station: 'Caidin Reach' } })
    expect(endMission(missions, 1).map(item => item.id)).toEqual([2])
  })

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

  it('se recale sur la liste du jeu sans perdre ce qui était connu', () => {
    const known = [mission(1), mission(2, { reward: 500 }), mission(3)]
    const checked = checkMissions(known, { active: [mission(2, { title: 'type', expiresAt: 'date' }), mission(9, { title: 'type' })], readyIds: [2] })
    expect(checked.map(item => item.id)).toEqual([2, 9])
    expect(checked[0]).toMatchObject({ title: 'Mission 2', reward: 500, expiresAt: 'date', readyToTurnIn: true })
  })
})

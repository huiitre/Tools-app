import { describe, expect, it } from 'vitest'
import type { Mission } from '../types/missions.types'
import { acceptMission, checkMissions, endMission, redirectMission } from './missionLog'

const mission = (id: number, changes: Partial<Mission> = {}): Mission => ({
  id, title: `Mission ${id}`, faction: 'San Xiang Monarchy', destination: { system: 'Rikba Atius', station: null },
  expiresAt: null, reward: null, targets: null, cargo: null, readyToTurnIn: false, ...changes,
})

describe('missions en cours', () => {
  it("suit une mission de l'acceptation à la fin", () => {
    let missions = acceptMission(acceptMission([], mission(1)), mission(2))
    missions = redirectMission(missions, 1, { system: 'Yoru', station: 'Caidin Reach' })
    expect(missions[0]).toMatchObject({ readyToTurnIn: true, destination: { system: 'Yoru', station: 'Caidin Reach' } })
    expect(endMission(missions, 1).map(item => item.id)).toEqual([2])
  })

  it('se recale sur la liste du jeu sans perdre ce qui était connu', () => {
    const known = [mission(1), mission(2, { reward: 500 }), mission(3)]
    const checked = checkMissions(known, { active: [mission(2, { title: 'type', expiresAt: 'date' }), mission(9, { title: 'type' })], readyIds: [2] })
    expect(checked.map(item => item.id)).toEqual([2, 9])
    expect(checked[0]).toMatchObject({ title: 'Mission 2', reward: 500, expiresAt: 'date', readyToTurnIn: true })
  })
})

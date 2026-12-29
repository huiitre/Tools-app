import { describe, expect, it } from 'vitest'
import type { Mission } from '../types/missions.types'
import { recordDeposit } from './cargoObjective'
import { missionProgress } from './missionProgress'

const mission = (id: number, changes: Partial<Mission> = {}): Mission => ({
  id, title: '', faction: null, destination: null, expiresAt: null, reward: null, targets: null, cargo: null, readyToTurnIn: false, ...changes,
})
const thorium = (id: number, needed: number, changes: Partial<Mission> = {}) =>
  mission(id, { cargo: { symbol: 'thorium', name: 'Thorium', needed, delivered: 0, depot: true }, ...changes })
const hold = (count: number) => [{ symbol: 'thorium', count }, { symbol: 'drones', count: 50 }]
const labels = (missions: Mission[], items: ReturnType<typeof hold> | null = null) =>
  Object.fromEntries(Object.entries(missionProgress(missions, items)).map(([id, progress]) => [id, progress.label]))

describe('avancement des missions', () => {
  it('compte les cibles, et se tait pour une mission sans objectif suivi', () => {
    const targets = { faction: 'F', needed: 20, destroyed: 12 }
    expect(labels([mission(1), mission(2, { targets }), mission(3, { targets: { ...targets, destroyed: null } }), mission(4, { targets, readyToTurnIn: true })]))
      .toEqual({ 2: '12 / 20', 3: '20 cibles', 4: 'À rendre' })
  })

  it('suit la marchandise en soute, puis dit où elle va', () => {
    expect(labels([thorium(1, 755)])).toEqual({ 1: '755 Thorium' })
    expect(labels([thorium(1, 755)], [])).toEqual({ 1: '0 / 755 Thorium' })
    expect(labels([thorium(1, 755)], hold(400))).toEqual({ 1: '400 / 755 Thorium' })
    expect(missionProgress([thorium(1, 755)], hold(800))).toEqual({ 1: { label: 'À déposer', done: true } })
    const direct = thorium(1, 30)
    expect(labels([{ ...direct, cargo: { ...direct.cargo!, depot: false } }], hold(30))).toEqual({ 1: 'À livrer' })
  })

  it("sert d'abord la mission qui expire en premier, sans compter deux fois", () => {
    const missions = [thorium(1, 100, { expiresAt: '2026-12-31T00:00:00Z' }), thorium(2, 100, { expiresAt: '2026-12-30T00:00:00Z' })]
    expect(labels(missions, hold(130))).toEqual({ 1: '30 / 100 Thorium', 2: 'À déposer' })
  })

  it('garde ce qui est déjà déposé, jusqu’au bout', () => {
    const partial = recordDeposit([thorium(1, 755)], 1, 500)
    expect(labels(partial, hold(100))).toEqual({ 1: '600 / 755 Thorium' })
    expect(labels(partial, hold(255))).toEqual({ 1: 'À déposer' })
    expect(labels(recordDeposit(partial, 1, 755), [])).toEqual({ 1: 'À rendre' })
  })
})

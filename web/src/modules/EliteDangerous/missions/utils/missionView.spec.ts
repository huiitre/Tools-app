import { describe, expect, it } from 'vitest'
import type { Mission } from '../types/missions.types'
import { missionTimeLeft, sortMissions } from './missionView'

const NOW = Date.parse('2026-12-28T12:00:00Z')
const mission = (id: number, changes: Partial<Mission> = {}): Mission => ({
  id, title: '', faction: null, destination: null, expiresAt: null, reward: null, targets: null, cargo: null, readyToTurnIn: false, ...changes,
})

describe('affichage des missions', () => {
  it("met les missions à rendre d'abord, puis les plus urgentes", () => {
    const sorted = sortMissions([
      mission(1), mission(2, { expiresAt: '2026-12-30T00:00:00Z' }), mission(3, { expiresAt: '2026-12-29T00:00:00Z' }), mission(4, { readyToTurnIn: true }), mission(5),
    ])
    expect(sorted.map(item => item.id)).toEqual([4, 3, 2, 1, 5])
  })

  it.each([
    ['2027-01-03T16:00:00Z', '6 j 4 h', false],
    ['2026-12-28T15:05:00Z', '3 h 05', false],
    ['2026-12-28T13:59:00Z', '1 h 59', true],
    ['2026-12-28T12:45:00Z', '45 min', true],
    ['2026-12-28T11:59:00Z', 'Expirée', true],
  ])('temps restant : %s', (expiresAt, label, urgent) => {
    expect(missionTimeLeft(expiresAt, NOW)).toEqual({ label, urgent })
  })

  it('laisse vide une mission sans date limite', () => {
    expect(missionTimeLeft(null, NOW)).toBeNull()
  })
})

import { describe, expect, it } from 'vitest'
import type { WeightLog } from '../../weightLogs/types/weightLogs.types'
import { monthWeeks, weekWeight } from './calendar.utils'

const log = (id: number, date: Date, weight: number): WeightLog => ({ id, weight, logDate: date.toISOString(), notes: null, waistCm: null })

describe('calendrier santé', () => {
  it('couvre le mois en semaines du lundi au dimanche, changement d\'heure compris', () => {
    const weeks = monthWeeks(2026, 9)
    expect(weeks).toHaveLength(5)
    expect(weeks[0][0]).toEqual({ key: '2026-09-28', day: 28, inMonth: false })
    expect(weeks[4][6]).toEqual({ key: '2026-11-01', day: 1, inMonth: false })
    expect(new Set(weeks.flat().map(day => day.key)).size).toBe(35)
  })

  it('compare la moyenne de la semaine à la précédente', () => {
    const logs = [log(4, new Date(2026, 11, 27, 23, 59), 82), log(3, new Date(2026, 11, 21, 0, 1), 83), log(2, new Date(2026, 11, 20, 23, 59), 84)]
    expect(weekWeight(logs, '2026-12-21')).toEqual({ average: 82.5, delta: -1.5 })
    expect(weekWeight(logs, '2026-12-14')).toEqual({ average: 84, delta: null })
    expect(weekWeight(logs, '2026-12-28')).toBeNull()
  })
})

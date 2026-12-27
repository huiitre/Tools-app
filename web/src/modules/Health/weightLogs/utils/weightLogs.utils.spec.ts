import { describe, expect, it } from 'vitest'
import type { WeightLog } from '../types/weightLogs.types'
import { toDateTimeInput } from '../../shared/utils/dates'
import { formatDelta, movingAverage, parseMeasure, WAIST_LIMITS, WEIGHT_LIMITS } from './weightLogs.utils'

const log = (id: number, date: Date, weight: number): WeightLog => ({ id, weight, logDate: date.toISOString(), notes: null, waistCm: null })

describe('pesées', () => {
  it('lit une mesure avec virgule ou point et refuse les fautes de frappe', () => {
    expect(parseMeasure(' 82,9 ', WEIGHT_LIMITS)).toBe(82.9)
    expect(parseMeasure('82.95', WEIGHT_LIMITS)).toBe(82.95)
    for (const text of ['', '829', '82,', '-82', '82,955', 'abc']) expect(parseMeasure(text, WEIGHT_LIMITS)).toBeNull()
    expect(parseMeasure('95,55', WAIST_LIMITS)).toBeNull()
  })

  it('affiche un écart signé', () => {
    expect([formatDelta(0.4), formatDelta(-1.25), formatDelta(0.001)]).toEqual(['+0,4', '−1,25', '='])
  })

  it('garde la date locale dans le champ de saisie', () => {
    expect(toDateTimeInput(new Date(2026, 0, 5, 7, 3))).toBe('2026-01-05T07:03')
  })

  it('moyenne les 7 derniers jours, sans la pesée du même jour une semaine avant', () => {
    const logs = [log(3, new Date(2026, 0, 8, 8), 80), log(2, new Date(2026, 0, 5, 8), 82), log(1, new Date(2026, 0, 1, 8), 90)]
    expect(movingAverage(logs).map(point => point.value)).toEqual([90, 86, 81])
  })
})

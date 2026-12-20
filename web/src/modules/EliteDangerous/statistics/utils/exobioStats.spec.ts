import { describe, expect, it } from 'vitest'
import { bucketPoints, bucketSizeFor, deathPoints, fullWindow, sampledPoints, scanPoints, soldPoints, windowTotals, DAY, HOUR } from './exobioStats'
import type { ExobioHistory, ExobioScanType } from '../types/statistics.types'

// Dates locales : pas de dépendance au fuseau de la machine de test.
const at = (day: number, hour: number, minute = 0) => new Date(2026, 11, day, hour, minute).toISOString()
const sample = (sampledAt: string, scanType: ExobioScanType, expectedValue = 1_000_000, bonusExpected = false, systemName = 'Sys A') =>
  ({ sampledAt, scanType, commanderName: 'c', speciesName: 'Stratum Tectonicas', variantName: 'Vert', systemName, bodyName: `${systemName} 1`, expectedValue, bonusExpected })

const history: ExobioHistory = {
  samples: [
    sample(at(10, 14, 0), 'Log'),
    sample(at(10, 14, 5), 'Sample'),
    sample(at(10, 14, 10), 'Analyse', 1_000_000, true),
    sample(at(10, 16, 0), 'Analyse', 2_000_000, false, 'Sys B'),
    sample(at(12, 9, 0), 'Analyse', 500_000),
  ],
  sales: [{ soldAt: at(11, 20), commanderName: 'c', stationName: 'Heart Healthcare Center', speciesCount: 2, total: 6_000_000 }],
  deaths: [{ diedAt: at(12, 10), commanderName: 'c', lostCount: 1, lostExpectedValue: 500_000 }],
}

describe('statistiques d\'exobiologie', () => {
  it('cumule les analyses (×5 attendu compris) et pose Log, Sample et morts sur la courbe', () => {
    const sampled = sampledPoints(history.samples)
    expect(sampled.map(p => p.value)).toEqual([5_000_000, 7_000_000, 7_500_000])
    expect(sampled[0].details).toContain('5,0 M (×5 attendu)')
    expect(scanPoints(history.samples, sampled).map(p => p.value)).toEqual([0, 0])
    expect(deathPoints(history.deaths, sampled)[0]).toMatchObject({ value: 7_500_000 })
    expect(soldPoints(history.sales)[0].details[1]).toBe('Heart Healthcare Center')
  })

  it('choisit la taille des barres selon la fenêtre', () => {
    expect(bucketSizeFor({ start: 0, end: 2 * DAY })).toBe('hour')
    expect(bucketSizeFor({ start: 0, end: 30 * DAY })).toBe('day')
    expect(bucketSizeFor({ start: 0, end: 365 * DAY })).toBe('month')
  })

  it('regroupe les analyses par heure et par jour, avec leurs systèmes', () => {
    expect(bucketPoints(history.samples, 'hour').map(p => p.value)).toEqual([5_000_000, 2_000_000, 500_000])
    const days = bucketPoints(history.samples, 'day')
    expect(days.map(p => p.value)).toEqual([7_000_000, 500_000])
    expect(days[0].details).toEqual(expect.arrayContaining(['Sys A', 'Sys B']))
  })

  it('totalise la fenêtre visible', () => {
    const window = { start: new Date(2026, 11, 10).getTime(), end: new Date(2026, 11, 11, 23).getTime() }
    expect(windowTotals(history, window)).toEqual({ sampled: 7_000_000, analyses: 2, sold: 6_000_000, sales: 1, lost: 0, deaths: 0, activeHours: 2, activeDays: 1 })
  })

  it('« Tout » part du premier événement', () => {
    expect(fullWindow(history, 0).start).toBe(new Date(2026, 11, 10, 14).getTime() - HOUR)
  })
})

import { DAY } from '../../shared/utils/dates'
import type { WeightLog } from '../types/weightLogs.types'

export interface MeasureLimits {
  min: number
  max: number
  decimals: number
}

// Bornes larges : elles n'arrêtent que les fautes de frappe (« 829 » pour « 82,9 »).
export const WEIGHT_LIMITS: MeasureLimits = { min: 20, max: 400, decimals: 2 }
export const WAIST_LIMITS: MeasureLimits = { min: 30, max: 300, decimals: 1 }

export interface AveragePoint {
  time: number
  value: number
}

// Virgule ou point ; null si la saisie n'est pas une mesure plausible.
export function parseMeasure(text: string, limits: MeasureLimits): number | null {
  const normalized = text.trim().replace(',', '.')
  if (!/^\d+(\.\d+)?$/.test(normalized)) return null
  const decimals = normalized.split('.')[1]?.length ?? 0
  const value = Number(normalized)
  return decimals <= limits.decimals && value >= limits.min && value <= limits.max ? value : null
}

export function formatMeasure(value: number): string {
  return value.toLocaleString('fr-FR', { minimumFractionDigits: 1, maximumFractionDigits: 2 })
}

export function formatDelta(delta: number): string {
  const rounded = Math.round(delta * 100) / 100
  if (rounded === 0) return '='
  return `${rounded > 0 ? '+' : '−'}${formatMeasure(Math.abs(rounded))}`
}

export function formatLogDate(iso: string): string {
  return new Date(iso).toLocaleString('fr-FR', { weekday: 'short', day: 'numeric', month: 'short', year: '2-digit', hour: '2-digit', minute: '2-digit' })
}

// Moyenne des pesées des 7 jours qui finissent à chaque pesée, de la plus ancienne à la plus récente.
export function movingAverage(weightLogs: WeightLog[]): AveragePoint[] {
  const points = weightLogs
    .map(weightLog => ({ time: new Date(weightLog.logDate).getTime(), value: weightLog.weight }))
    .sort((a, b) => a.time - b.time)
  return points.map(point => {
    const week = points.filter(other => other.time > point.time - 7 * DAY && other.time <= point.time)
    return { time: point.time, value: week.reduce((total, other) => total + other.value, 0) / week.length }
  })
}

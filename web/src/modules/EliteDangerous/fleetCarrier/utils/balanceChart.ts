import type { ChartPoint, ChartSeries } from '@/components/charts/timeSeriesChart.types'
import type { BalanceProjection } from '../types/fleetCarrier.types'

const WEEK_MS = 7 * 86_400_000
// Deux ans suffisent à décider ; au-delà la courbe n'apprend rien.
const MAX_WEEKS = 104

const credits = (value: number) => `${value.toLocaleString('fr-FR')} cr`
const day = (time: number) => new Date(time).toLocaleDateString('fr-FR', { day: 'numeric', month: 'long', year: 'numeric' })

// Solde après chaque prélèvement, jusqu'à épuisement, et le seuil d'alerte en face.
export function balanceSeries(projection: BalanceProjection, now: number): ChartSeries[] {
  const threshold = projection.thresholdWeeks * projection.weeklyUpkeep
  const balance: ChartPoint[] = [{ time: now, value: projection.estimatedBalance, details: [credits(projection.estimatedBalance), "Aujourd'hui"] }]
  const firstCharge = Date.parse(projection.nextChargeAt)
  for (let week = 1; week <= Math.min(projection.weeksCovered, MAX_WEEKS); week++) {
    const time = firstCharge + (week - 1) * WEEK_MS
    const value = projection.estimatedBalance - week * projection.weeklyUpkeep
    balance.push({ time, value, details: [credits(value), `Après le prélèvement du ${day(time)}`] })
  }
  const last = balance[balance.length - 1].time
  const details = [credits(threshold), "Seuil d'alerte"]
  return [
    { key: 'balance', label: 'Solde prévu', kind: 'step', color: 0, panel: 0, points: balance, symbolSize: 5 },
    { key: 'threshold', label: "Seuil d'alerte", kind: 'step', color: 1, panel: 0, points: [{ time: now, value: threshold, details }, { time: last, value: threshold, details }] },
  ]
}

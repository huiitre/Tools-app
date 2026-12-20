import type { ChartPoint, ChartWindow } from '@/components/charts/timeSeriesChart.types'
import type { ExobioBucketSize, ExobioDeathEntry, ExobioHistory, ExobioSaleEntry, ExobioSampleEntry, ExobioTotals } from '../types/statistics.types'
import { payout } from '@/modules/EliteDangerous/exobiology/utils/bioPredict'
import { formatCredits } from '@/modules/EliteDangerous/exobiology/utils/formatCredits'

const HOUR = 3_600_000
const DAY = 24 * HOUR

const timeOf = (iso: string) => new Date(iso).getTime()
const inWindow = (time: number, window: ChartWindow) => time >= window.start && time <= window.end
const isAnalysis = (sample: ExobioSampleEntry) => sample.scanType === 'Analyse'

export const samplePayout = (sample: ExobioSampleEntry) => (isAnalysis(sample) ? payout(sample.expectedValue, sample.bonusExpected) : 0)

const dateTime = (time: number) =>
  new Date(time).toLocaleString('fr-FR', { day: 'numeric', month: 'short', year: 'numeric', hour: '2-digit', minute: '2-digit' })

const place = (sample: ExobioSampleEntry) => {
  if (sample.bodyName) return sample.bodyName
  return sample.systemName ?? 'Système inconnu'
}

function sampleDetails(sample: ExobioSampleEntry): string[] {
  const lines = [`${sample.variantName || sample.speciesName} · ${sample.scanType}`, place(sample), dateTime(timeOf(sample.sampledAt))]
  if (isAnalysis(sample)) {
    lines.push(sample.bonusExpected ? `${formatCredits(samplePayout(sample))} (×5 attendu)` : formatCredits(samplePayout(sample)))
  }
  return lines
}

// Cumul de ce qui a été prélevé (montant attendu des analyses), une marche par analyse.
export function sampledPoints(samples: ExobioSampleEntry[]): ChartPoint[] {
  let total = 0
  return samples.filter(isAnalysis).map(sample => {
    total += samplePayout(sample)
    return { time: timeOf(sample.sampledAt), value: total, details: sampleDetails(sample) }
  })
}

// Cumul prélevé au moment donné (dernière marche à cette heure ou avant).
function cumulativeAt(points: ChartPoint[], time: number): number {
  let value = 0
  for (const point of points) {
    if (point.time > time) break
    value = point.value
  }
  return value
}

// Log et Sample posés sur la courbe du cumul prélevé (ils ne rapportent rien).
export function scanPoints(samples: ExobioSampleEntry[], sampled: ChartPoint[]): ChartPoint[] {
  return samples.filter(sample => !isAnalysis(sample)).map(sample => {
    const time = timeOf(sample.sampledAt)
    return { time, value: cumulativeAt(sampled, time), details: sampleDetails(sample) }
  })
}

// Cumul de ce qui a été vendu (montant réel), une marche par vente.
export function soldPoints(sales: ExobioSaleEntry[]): ChartPoint[] {
  let total = 0
  return sales.map(sale => {
    total += sale.total
    const species = `${sale.speciesCount} espèce${sale.speciesCount > 1 ? 's' : ''}`
    return { time: timeOf(sale.soldAt), value: total, details: [`Vente · ${formatCredits(sale.total)}`, sale.stationName ?? 'Station inconnue', species, dateTime(timeOf(sale.soldAt))] }
  })
}

// Morts posées sur la courbe du cumul prélevé.
export function deathPoints(deaths: ExobioDeathEntry[], sampled: ChartPoint[]): ChartPoint[] {
  return deaths.map(death => {
    const time = timeOf(death.diedAt)
    const lost = `${death.lostCount} analyse${death.lostCount > 1 ? 's' : ''} perdue${death.lostCount > 1 ? 's' : ''}`
    return { time, value: cumulativeAt(sampled, time), details: [`Mort · ${formatCredits(death.lostExpectedValue)} perdus`, lost, dateTime(time)] }
  })
}

// Barres par heure jusqu'à 3 jours visibles, par jour jusqu'à 4 mois, par mois au-delà.
export function bucketSizeFor(window: ChartWindow): ExobioBucketSize {
  const span = window.end - window.start
  if (span <= 3 * DAY) return 'hour'
  if (span <= 120 * DAY) return 'day'
  return 'month'
}

// Début de la tranche, en heure locale.
export function bucketStart(time: number, size: ExobioBucketSize): number {
  const date = new Date(time)
  if (size === 'hour') return new Date(date.getFullYear(), date.getMonth(), date.getDate(), date.getHours()).getTime()
  if (size === 'day') return new Date(date.getFullYear(), date.getMonth(), date.getDate()).getTime()
  return new Date(date.getFullYear(), date.getMonth(), 1).getTime()
}

const BUCKET_LABEL: Record<ExobioBucketSize, (time: number) => string> = {
  hour: time => new Date(time).toLocaleString('fr-FR', { day: 'numeric', month: 'short', hour: '2-digit', minute: '2-digit' }),
  day: time => new Date(time).toLocaleDateString('fr-FR', { weekday: 'short', day: 'numeric', month: 'short', year: 'numeric' }),
  month: time => new Date(time).toLocaleDateString('fr-FR', { month: 'long', year: 'numeric' }),
}

// Montant prélevé par tranche (analyses), une barre par tranche non vide, centrée sur sa tranche.
export function bucketPoints(samples: ExobioSampleEntry[], size: ExobioBucketSize): ChartPoint[] {
  const buckets = new Map<number, { total: number; count: number; systems: Set<string> }>()
  for (const sample of samples.filter(isAnalysis)) {
    const start = bucketStart(timeOf(sample.sampledAt), size)
    const bucket = buckets.get(start) ?? { total: 0, count: 0, systems: new Set<string>() }
    bucket.total += samplePayout(sample)
    bucket.count++
    if (sample.systemName) bucket.systems.add(sample.systemName)
    buckets.set(start, bucket)
  }
  return [...buckets.entries()].sort(([a], [b]) => a - b).map(([start, bucket]) => ({
    time: start,
    value: bucket.total,
    details: [
      BUCKET_LABEL[size](start),
      `${formatCredits(bucket.total)} · ${bucket.count} analyse${bucket.count > 1 ? 's' : ''}`,
      ...[...bucket.systems].slice(0, 4),
      ...(bucket.systems.size > 4 ? [`+ ${bucket.systems.size - 4} système${bucket.systems.size > 5 ? 's' : ''}`] : []),
    ],
  }))
}

export function windowTotals(history: ExobioHistory, window: ChartWindow): ExobioTotals {
  const samples = history.samples.filter(sample => inWindow(timeOf(sample.sampledAt), window))
  const analyses = samples.filter(isAnalysis)
  const sales = history.sales.filter(sale => inWindow(timeOf(sale.soldAt), window))
  const deaths = history.deaths.filter(death => inWindow(timeOf(death.diedAt), window))
  return {
    sampled: analyses.reduce((total, sample) => total + samplePayout(sample), 0),
    analyses: analyses.length,
    sold: sales.reduce((total, sale) => total + sale.total, 0),
    sales: sales.length,
    lost: deaths.reduce((total, death) => total + death.lostExpectedValue, 0),
    deaths: deaths.length,
    activeHours: new Set(samples.map(sample => bucketStart(timeOf(sample.sampledAt), 'hour'))).size,
    activeDays: new Set(analyses.map(sample => bucketStart(timeOf(sample.sampledAt), 'day'))).size,
  }
}

// Fenêtre de « Tout » : du premier événement à maintenant.
export function fullWindow(history: ExobioHistory, now: number): ChartWindow {
  const times = [...history.samples.map(s => s.sampledAt), ...history.sales.map(s => s.soldAt), ...history.deaths.map(d => d.diedAt)].map(timeOf)
  const first = times.length ? Math.min(...times) : now - 30 * DAY
  return { start: first - HOUR, end: now }
}

export { DAY, HOUR }

import type { OrganicSampleScan, SampleMark, SamplePoint, SamplingSeries, SurfacePosition } from '@/modules/EliteDangerous/exobiology/types/exobiology.types'
import { findSpecies } from './exobioKnowledge'

// Distance au sol, en mètres, entre deux points d'un astre de rayon radiusM (formule de haversine).
export function surfaceDistanceM(a: SamplePoint, b: SamplePoint, radiusM: number): number {
  const [lat1, lat2] = [a.latitude, b.latitude].map(toRadians)
  const dLat = lat2 - lat1
  const dLon = toRadians(b.longitude - a.longitude)
  const h = Math.sin(dLat / 2) ** 2 + Math.cos(lat1) * Math.cos(lat2) * Math.sin(dLon / 2) ** 2
  return 2 * radiusM * Math.asin(Math.min(1, Math.sqrt(h)))
}

// Les 3 prélèvements sont faits, il ne manque que l'analyse.
export function awaitsAnalysis(series: SamplingSeries): boolean {
  return series.stage >= 3
}

// Boussole seulement près de l'astre de la série ; en attente d'analyse, affichée partout : elle se termine n'importe où.
export function compassSeries(series: SamplingSeries | null, nearbyBodyId: number | null, systemAddress: number | null): SamplingSeries | null {
  if (series && awaitsAnalysis(series)) return series
  if (!series || series.bodyId !== nearbyBodyId || series.systemAddress !== systemAddress) return null
  return series
}

// Un Log ouvre une série, Sample la poursuit, l'analyse la termine (null).
export function recordSample(series: SamplingSeries | null, scan: OrganicSampleScan, position: SurfacePosition | null): SamplingSeries | null {
  if (scan.scanType === 'Analyse') return null
  const same = series !== null && series.speciesSymbol === scan.speciesSymbol && series.bodyId === scan.bodyId && series.systemAddress === scan.systemAddress
  const base = scan.scanType === 'Log' || !same ? newSeries(scan, position) : series
  const point = position ? [{ latitude: position.latitude, longitude: position.longitude }] : []
  return {
    ...base,
    bodyName: base.bodyName ?? position?.bodyName ?? null,
    stage: scan.scanType === 'Log' ? 1 : Math.min(3, base.stage + 1),
    points: [...base.points, ...point],
  }
}

function newSeries(scan: OrganicSampleScan, position: SurfacePosition | null): SamplingSeries {
  const species = findSpecies(scan.speciesSymbol) ?? findSpecies(scan.speciesLabel)
  return {
    systemAddress: scan.systemAddress,
    bodyId: scan.bodyId,
    bodyName: position?.bodyName ?? null,
    speciesSymbol: scan.speciesSymbol,
    species: species?.name ?? scan.speciesLabel,
    value: species?.value ?? null,
    colonyRangeM: species?.colonyRangeM ?? null,
    stage: 0,
    points: [],
  }
}

// Mesurable seulement à la surface de l'astre de la série, avec au moins un prélèvement localisé.
export function isMeasurable(series: SamplingSeries, position: SurfacePosition | null): position is SurfacePosition {
  return position !== null && series.points.length > 0 && series.bodyName === position.bodyName
}

// Prélèvements autour du commandant, tournés selon son cap : ce qui est devant lui est en haut.
export function sampleMarks(series: SamplingSeries, position: SurfacePosition): SampleMark[] {
  const cosLat = Math.cos(toRadians(position.latitude))
  const heading = toRadians(position.heading)
  return series.points.map(point => {
    const east = toRadians(point.longitude - position.longitude) * position.radiusM * cosLat
    const north = toRadians(point.latitude - position.latitude) * position.radiusM
    return {
      x: east * Math.cos(heading) - north * Math.sin(heading),
      y: east * Math.sin(heading) + north * Math.cos(heading),
      distanceM: surfaceDistanceM(point, position, position.radiusM),
    }
  })
}

export function nearestDistanceM(marks: SampleMark[]): number | null {
  return marks.length ? Math.min(...marks.map(mark => mark.distanceM)) : null
}

// Angle suivant par le plus court chemin (359° → 1° tourne de 2°, pas de 358°) : l'animation suit le bord du cadran.
export function nearestTurn(current: number, target: number): number {
  const delta = ((target - current) % 360 + 540) % 360 - 180
  return current + delta
}

function toRadians(degrees: number): number {
  return degrees * Math.PI / 180
}

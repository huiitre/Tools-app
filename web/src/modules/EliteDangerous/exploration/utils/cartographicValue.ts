import type { ScannedBody } from '@/modules/EliteDangerous/exploration/types/exploration.types'

// Estimation de ce qu'Universal Cartographics paie pour un astre (formule de la communauté, reprise d'Elite Nexus).

const MASS_TERM = 0.56591828
export const FULL_SCAN_BONUS_PER_BODY = 1_000
export const FULL_MAP_BONUS_PER_BODY = 10_000

interface PlanetValueOptions {
  firstDiscoverer: boolean
  mapped: boolean
  firstMapped: boolean
  efficient: boolean
  odyssey: boolean
}

export function planetK(planetClass: string, terraformable: boolean): number {
  const c = planetClass.toLowerCase()
  if (c.includes('metal rich')) return 21_790
  if (c.includes('ammonia world')) return 96_932
  if (c.includes('sudarsky class i gas giant')) return 1_656
  if (c.includes('high metal content') || c.includes('sudarsky class ii gas giant')) return 9_654 + (terraformable ? 100_677 : 0)
  // Les mondes semblables à la Terre ont toujours le bonus terraformable.
  if (c.includes('earthlike') || c.includes('earth-like')) return 64_831 + 116_295
  if (c === 'water world') return 64_831 + (terraformable ? 116_295 : 0)
  return 300 + (terraformable ? 93_328 : 0)
}

export function starK(starType: string): number {
  if (starType === 'N' || starType === 'H') return 22_628
  if (starType === 'SupermassiveBlackHole') return 33.5678
  if (starType.startsWith('D')) return 14_057
  return 1_200
}

export function planetValue(k: number, massEm: number, options: PlanetValueOptions): number {
  let multiplier = 1
  if (options.mapped) {
    if (options.firstDiscoverer && options.firstMapped) multiplier = 3.699622554
    else if (options.firstMapped) multiplier = 8.0956
    else multiplier = 10 / 3
  }
  let value = (k + k * MASS_TERM * Math.pow(Math.max(massEm, 0), 0.2)) * multiplier
  if (options.mapped) {
    if (options.odyssey) value += Math.max(value * 0.3, 555)
    if (options.efficient) value *= 1.25
  }
  value = Math.max(value, 500)
  if (options.firstDiscoverer) value *= 2.6
  return Math.round(value)
}

export function starValue(starType: string, stellarMass: number, firstDiscoverer: boolean): number {
  const k = starK(starType)
  let value = k + Math.max(stellarMass, 0) * k / 66.25
  if (firstDiscoverer) value *= 2.6
  return Math.round(value)
}

// Valeur actuelle : cartographiée si le DSS est passé, sinon celle du scan.
export function bodyValue(body: ScannedBody, odyssey: boolean): number {
  const firstDiscoverer = body.wasDiscovered === false
  if (body.kind === 'star') return starValue(body.starType ?? '', body.stellarMass ?? 1, firstDiscoverer)
  if (body.kind !== 'planet') return 0
  const k = planetK(body.planetClass ?? '', body.terraformable)
  const efficient = body.probesUsed === null || body.efficiencyTarget === null || body.probesUsed <= body.efficiencyTarget
  return planetValue(k, body.massEm ?? 0, { firstDiscoverer, mapped: body.mapped, firstMapped: body.wasMapped === false, efficient, odyssey })
}

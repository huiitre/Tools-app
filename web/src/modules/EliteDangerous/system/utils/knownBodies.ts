import { findGenus } from '@/modules/EliteDangerous/exobiology/utils/exobioKnowledge'
import type { BodyFootfall, CurrentSystem, KnownBody, KnownSystem, SystemBody } from '@/modules/EliteDangerous/system/types/system.types'
import { shortBodyName } from './currentSystem'

// Lancement d'Odyssey (19/05/2021) : avant, personne ne marchait sur les planètes.
const ODYSSEY_LAUNCH = Date.UTC(2021, 4, 19)
export const FOOTFALL_LOOKUPS_PER_CALL = 6

// Foulé d'après la base seule : probablement pas si elle n'a rien reçu sur l'astre depuis Odyssey (règle d'Elite Nexus).
function footfallGuess(known: KnownBody): boolean | null {
  if (known.kind !== 'planet' || !known.updatedAt) return null
  return Date.parse(known.updatedAt) < ODYSSEY_LAUNCH ? false : null
}

function fromKnown(system: CurrentSystem, known: KnownBody, source: string, existing: SystemBody | undefined): SystemBody {
  return {
    bodyId: known.bodyId,
    name: known.name,
    shortName: shortBodyName(system.name, known.name),
    kind: known.kind,
    type: known.type,
    distanceLs: known.distanceLs,
    landable: known.landable,
    terraformable: known.terraformable,
    wasDiscovered: null,
    wasMapped: null,
    // Les signaux vus par le commandant (FSS, DSS) priment sur ceux de la base.
    biologicalSignals: existing?.biologicalSignals || known.biologicalSignals,
    geologicalSignals: existing?.geologicalSignals || known.geologicalSignals,
    genera: existing?.genera.length
      ? existing.genera
      : known.genera.map(symbol => ({ symbol, label: findGenus(symbol)?.name ?? symbol })),
    details: {
      parents: known.parents,
      luminosity: known.luminosity,
      atmosphereType: null,
      atmosphere: known.atmosphere,
      atmosphereComposition: known.atmosphereComposition,
      gravity: known.gravity,
      temperatureK: known.temperatureK,
      pressure: known.pressure,
      volcanism: known.volcanism,
      materials: known.materials,
      orbitalPeriodS: known.orbitalPeriodS,
      wasFootfalled: footfallGuess(known),
      massEm: known.massEm,
      stellarMass: known.stellarMass,
    },
    organics: existing?.organics ?? [],
    knownFrom: source,
  }
}

// Ajoute les astres connus de la base ; un astre déjà scanné par le commandant n'est pas touché.
export function recordKnownBodies(system: CurrentSystem, known: KnownSystem): CurrentSystem {
  const bodies = [...system.bodies]
  for (const body of known.bodies) {
    const index = bodies.findIndex(item => item.bodyId === body.bodyId)
    const existing = index >= 0 ? bodies[index] : undefined
    if (existing && existing.kind !== null) continue
    const merged = fromKnown(system, body, known.source, existing)
    if (index >= 0) bodies[index] = merged
    else bodies.push(merged)
  }
  bodies.sort((a, b) => (a.distanceLs ?? Infinity) - (b.distanceLs ?? Infinity) || a.bodyId - b.bodyId)
  return { ...system, bodies }
}

// Astres connus de la base dont le foulé reste à demander : atterrissables, biologiques, les plus proches d'abord.
export function footfallCandidates(system: CurrentSystem): number[] {
  return system.bodies
    .filter(body => body.knownFrom !== null && body.kind === 'planet' && body.landable && body.biologicalSignals > 0)
    .filter(body => body.details?.wasFootfalled === null)
    .slice(0, FOOTFALL_LOOKUPS_PER_CALL)
    .map(body => body.bodyId)
}

// Le foulé trouvé ne s'applique qu'aux astres pas encore scannés : le scan du commandant fait foi.
export function recordFootfall(system: CurrentSystem, footfalls: BodyFootfall[]): CurrentSystem {
  const bodies = system.bodies.map(body => {
    const found = footfalls.find(item => item.bodyId === body.bodyId)
    if (!found || found.wasFootfalled === null || body.knownFrom === null || !body.details) return body
    return { ...body, details: { ...body.details, wasFootfalled: found.wasFootfalled } }
  })
  return { ...system, bodies }
}

const SOURCE_LABELS: Record<string, string> = { spansh: 'Spansh', edsm: 'EDSM' }

export function knownFromTitle(source: string): string {
  return `Connu de ${SOURCE_LABELS[source] ?? source}, pas encore scanné`
}

import type { BodySignals, CurrentSystem, OrganicSample, ScannedBody, SystemBody } from '@/modules/EliteDangerous/system/types/system.types'

export function emptySystem(id64: number, name: string, starPos: number[] | null = null, populated = false, jumpStarClass: string | null = null): CurrentSystem {
  return { id64, name, starPos, populated, jumpStarClass, bodyCount: null, allBodiesFound: false, bodies: [] }
}

// Classe de l'étoile près de laquelle on arrive : connue dès le saut, sinon par l'étoile scannée à 0 Ls.
export function arrivalStarClass(system: CurrentSystem | null): string | null {
  if (!system) return null
  return system.jumpStarClass ?? system.bodies.find(body => body.kind === 'star' && body.distanceLs === 0)?.type ?? null
}

// Première découverte : un astre scanné que personne n'avait découvert (règle d'Elite Nexus).
export function isFirstDiscovery(system: CurrentSystem | null): boolean {
  return system?.bodies.some(body => body.wasDiscovered === false) ?? false
}

export function shortBodyName(systemName: string, bodyName: string): string {
  return bodyName.startsWith(`${systemName} `) ? bodyName.slice(systemName.length + 1) : bodyName
}

function blankBody(system: CurrentSystem, bodyId: number, name: string): SystemBody {
  return {
    bodyId, name, shortName: shortBodyName(system.name, name),
    kind: null, type: null, distanceLs: null, landable: false, terraformable: false,
    wasDiscovered: null, wasMapped: null, biologicalSignals: 0, geologicalSignals: 0, genera: [],
    details: null, organics: [], knownFrom: null,
  }
}

// Un astre peut être connu par ses signaux avant d'être scanné : chaque information complète la fiche existante.
function withBody(system: CurrentSystem, bodyId: number, name: string, update: (body: SystemBody) => SystemBody): CurrentSystem {
  const existing = system.bodies.find(body => body.bodyId === bodyId) ?? blankBody(system, bodyId, name)
  const others = system.bodies.filter(body => body.bodyId !== bodyId)
  return { ...system, bodies: sortByDistance([...others, update(existing)]) }
}

function sortByDistance(bodies: SystemBody[]): SystemBody[] {
  return bodies.sort((a, b) => (a.distanceLs ?? Infinity) - (b.distanceLs ?? Infinity) || a.bodyId - b.bodyId)
}

export function recordScan(system: CurrentSystem, scan: ScannedBody): CurrentSystem {
  return withBody(system, scan.bodyId, scan.name, body => ({ ...body, ...scan, shortName: body.shortName, knownFrom: null }))
}

export function recordSignals(system: CurrentSystem, signals: BodySignals): CurrentSystem {
  return withBody(system, signals.bodyId, signals.name, body => ({
    ...body,
    biologicalSignals: signals.biological,
    geologicalSignals: signals.geological,
    // Le scan FSS ne donne pas les genres : ne pas effacer ceux du scan de surface.
    genera: signals.genera.length > 0 ? signals.genera : body.genera,
  }))
}

// Le jeu ne garde qu'une série entamée : un nouveau Log jette les autres, une mort les jette toutes. Les analysées restent.
export function dropUnfinishedOrganics(system: CurrentSystem, keep: { bodyId: number; species: string } | null = null): CurrentSystem {
  let changed = false
  const bodies = system.bodies.map(body => {
    const organics = body.organics.filter(organic => organic.analysed || (body.bodyId === keep?.bodyId && organic.species === keep.species))
    if (organics.length === body.organics.length) return body
    changed = true
    return { ...body, organics }
  })
  return changed ? { ...system, bodies } : system
}

// « Log » = 1er échantillon (recommencé si l'espèce n'était pas analysée), « Sample » = suivant, « Analyse » = analysée.
export function recordOrganic(system: CurrentSystem, sample: OrganicSample): CurrentSystem {
  const body = system.bodies.find(item => item.bodyId === sample.bodyId)
  if (!body) return system
  const kept = sample.scanType === 'Log' ? dropUnfinishedOrganics(system, { bodyId: body.bodyId, species: sample.species }) : system
  return withBody(kept, body.bodyId, body.name, current => {
    const existing = current.organics.find(organic => organic.species === sample.species)
    const before = existing?.samples ?? 0
    let samples = Math.min(3, before + 1)
    const analysed = sample.scanType === 'Analyse' || existing?.analysed === true
    if (analysed) samples = 3
    else if (sample.scanType === 'Log') samples = 1
    const organic = {
      species: sample.species,
      speciesLabel: sample.speciesLabel,
      variantLabel: sample.variantLabel ?? existing?.variantLabel ?? null,
      samples,
      analysed,
      wasLogged: sample.wasLogged ?? existing?.wasLogged ?? null,
    }
    const organics = existing
      ? current.organics.map(item => item.species === sample.species ? organic : item)
      : [...current.organics, organic]
    return { ...current, organics }
  })
}

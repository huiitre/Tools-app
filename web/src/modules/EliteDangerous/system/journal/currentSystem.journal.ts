import { subscribeJournal } from '@/modules/EliteDangerous/journal/journal.dispatcher'
import type { JournalEvent } from '@/modules/EliteDangerous/journal/journal.types'
import { useCurrentSystemStore } from '@/modules/EliteDangerous/system/store/currentSystem.store'
import type { GasShare, ParentKind, ParentRef } from '@/modules/EliteDangerous/exobiology/types/exobiology.types'
import type { BodyDetails, BodySignals, OrganicSample, OrganicScanType, ScannedBody } from '@/modules/EliteDangerous/system/types/system.types'

// Traduit les événements de scan du journal en contenu du système : seul fichier de ce domaine à connaître leur format.

interface SystemEvent extends JournalEvent {
  StarSystem: string
  SystemAddress: number
  StarPos?: number[]
  Population?: number
}

interface NamedShare {
  Name: string
  Percent: number
}

interface ScanEvent extends JournalEvent {
  BodyName: string
  BodyID: number
  SystemAddress: number
  DistanceFromArrivalLS: number
  // L'un ou l'autre ; aucun des deux pour une ceinture d'astéroïdes.
  StarType?: string
  PlanetClass?: string
  Landable?: boolean
  TerraformState?: string
  WasDiscovered: boolean
  WasMapped: boolean
  WasFootfalled?: boolean
  // [{ "Star": 2 }, { "Null": 0 }] : du plus proche au plus lointain.
  Parents?: Array<Record<string, number>>
  Luminosity?: string
  AtmosphereType?: string
  Atmosphere?: string
  AtmosphereComposition?: NamedShare[]
  SurfaceGravity?: number
  SurfaceTemperature?: number
  SurfacePressure?: number
  Volcanism?: string
  Materials?: NamedShare[]
  OrbitalPeriod?: number
  MassEM?: number
  StellarMass?: number
}

interface SignalsEvent extends JournalEvent {
  BodyName: string
  BodyID: number
  SystemAddress: number
  Signals: Array<{ Type: string; Count: number }>
  Genuses?: Array<{ Genus: string; Genus_Localised?: string }>
}

interface OrganicEvent extends JournalEvent {
  ScanType: OrganicScanType
  Species: string
  Species_Localised?: string
  Variant_Localised?: string
  WasLogged?: boolean
  SystemAddress: number
  Body: number
}

interface DiscoveryEvent extends JournalEvent {
  SystemAddress: number
  BodyCount?: number
}

const PARENT_KINDS: Record<string, ParentKind> = { Star: 'star', Planet: 'planet', Null: 'barycentre', Ring: 'ring' }

function toParents(parents: Array<Record<string, number>>): ParentRef[] {
  const refs: ParentRef[] = []
  for (const parent of parents) {
    const key = Object.keys(parent)[0]
    if (key && PARENT_KINDS[key]) refs.push({ kind: PARENT_KINDS[key], id: parent[key] })
  }
  return refs
}

function toShares(shares: NamedShare[] | undefined): GasShare[] {
  return (shares ?? []).map(share => ({ name: share.Name, percent: share.Percent }))
}

function toDetails(event: ScanEvent): BodyDetails {
  return {
    parents: toParents(event.Parents ?? []),
    luminosity: event.Luminosity ?? null,
    atmosphereType: event.AtmosphereType ?? null,
    atmosphere: event.Atmosphere ?? null,
    atmosphereComposition: toShares(event.AtmosphereComposition),
    gravity: event.SurfaceGravity ?? null,
    temperatureK: event.SurfaceTemperature ?? null,
    pressure: event.SurfacePressure ?? null,
    volcanism: event.Volcanism ?? null,
    materials: toShares(event.Materials),
    orbitalPeriodS: event.OrbitalPeriod ?? null,
    wasFootfalled: event.WasFootfalled ?? null,
    massEm: event.MassEM ?? null,
    stellarMass: event.StellarMass ?? null,
  }
}

function toScan(event: ScanEvent): ScannedBody | null {
  const type = event.StarType ?? event.PlanetClass
  if (!type) return null
  return {
    bodyId: event.BodyID,
    name: event.BodyName,
    kind: event.StarType ? 'star' : 'planet',
    type,
    distanceLs: event.DistanceFromArrivalLS,
    landable: event.Landable === true,
    terraformable: !!event.TerraformState,
    wasDiscovered: event.WasDiscovered,
    wasMapped: event.WasMapped,
    details: toDetails(event),
  }
}

function signalCount(event: SignalsEvent, type: string): number {
  return event.Signals.find(signal => signal.Type === type)?.Count ?? 0
}

function toSignals(event: SignalsEvent): BodySignals {
  return {
    bodyId: event.BodyID,
    name: event.BodyName,
    biological: signalCount(event, '$SAA_SignalType_Biological;'),
    geological: signalCount(event, '$SAA_SignalType_Geological;'),
    genera: (event.Genuses ?? []).map(genus => ({ symbol: genus.Genus, label: genus.Genus_Localised ?? genus.Genus })),
  }
}

function toOrganic(event: OrganicEvent): OrganicSample {
  return {
    bodyId: event.Body,
    scanType: event.ScanType,
    species: event.Species,
    speciesLabel: event.Species_Localised ?? event.Species,
    variantLabel: event.Variant_Localised ?? null,
    wasLogged: event.WasLogged ?? null,
  }
}

export function connectCurrentSystemToJournal(): void {
  const current = useCurrentSystemStore()

  // Bases de la galaxie interrogées à une arrivée en direct, jamais pour chaque système de l'historique relu.
  const onArrival = (event: JournalEvent, live: boolean) => {
    const arrival = event as SystemEvent
    current.enterSystem(arrival.SystemAddress, arrival.StarSystem, arrival.StarPos ?? null, (arrival.Population ?? 0) > 0)
    if (live) void current.loadKnownBodies(arrival.SystemAddress)
  }

  const onSignals = (event: JournalEvent) => {
    const signals = event as SignalsEvent
    current.addSignals(signals.SystemAddress, toSignals(signals))
  }

  subscribeJournal({
    onReset: () => current.reset(),
    // Au démarrage, le système où l'on se trouve est interrogé une fois, pas ceux de l'historique.
    onHistoryLoaded: () => {
      if (current.system) void current.loadKnownBodies(current.system.id64)
    },
    handlers: {
      Location: onArrival,
      FSDJump: onArrival,
      CarrierJump: onArrival,
      Scan: (event) => {
        const scan = toScan(event as ScanEvent)
        if (scan) current.addScan((event as ScanEvent).SystemAddress, scan)
      },
      FSSBodySignals: onSignals,
      SAASignalsFound: onSignals,
      ScanOrganic: (event) => {
        const organic = event as OrganicEvent
        current.addOrganic(organic.SystemAddress, toOrganic(organic))
      },
      Died: () => current.dropUnfinishedSamples(),
      FSSDiscoveryScan: (event) => {
        const discovery = event as DiscoveryEvent
        if (discovery.BodyCount !== undefined) current.setBodyCount(discovery.SystemAddress, discovery.BodyCount)
      },
      FSSAllBodiesFound: (event) => current.markAllBodiesFound((event as DiscoveryEvent).SystemAddress),
    },
  })
}

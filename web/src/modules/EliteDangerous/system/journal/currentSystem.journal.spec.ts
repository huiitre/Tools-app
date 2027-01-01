import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import type { JournalEvent } from '@/modules/EliteDangerous/journal/journal.types'
import { arrivalStarClass, isFirstDiscovery } from '@/modules/EliteDangerous/system/utils/currentSystem'

// Événements du journal réel (19/12/2026), réduits aux champs utiles.
const SYSTEM = 'Scheau Phoe XE-U b50-1'
const ID = 2791594270129
const jump: JournalEvent = { timestamp: 't', event: 'FSDJump', StarSystem: SYSTEM, SystemAddress: ID, StarPos: [0, 0, 0] }
const honk: JournalEvent = { timestamp: 't', event: 'FSSDiscoveryScan', Progress: 0.18, BodyCount: 24, NonBodyCount: 7, SystemName: SYSTEM, SystemAddress: ID }
const star: JournalEvent = { timestamp: 't', event: 'Scan', ScanType: 'AutoScan', BodyName: `${SYSTEM} A`, BodyID: 1, SystemAddress: ID, DistanceFromArrivalLS: 0, StarType: 'K', WasDiscovered: true, WasMapped: false }
const belt: JournalEvent = { timestamp: 't', event: 'Scan', BodyName: `${SYSTEM} A A Belt Cluster 1`, BodyID: 2, SystemAddress: ID, DistanceFromArrivalLS: 5, WasDiscovered: true, WasMapped: false }
const planet: JournalEvent = { timestamp: 't', event: 'Scan', ScanType: 'Detailed', BodyName: `${SYSTEM} B 7`, BodyID: 28, SystemAddress: ID, DistanceFromArrivalLS: 24.04, PlanetClass: 'High metal content body', TerraformState: '', Landable: true, WasDiscovered: true, WasMapped: true }
const fssSignals: JournalEvent = { timestamp: 't', event: 'FSSBodySignals', BodyName: `${SYSTEM} B 7`, BodyID: 28, SystemAddress: ID, Signals: [{ Type: '$SAA_SignalType_Biological;', Type_Localised: 'Biologique', Count: 1 }, { Type: '$PlanetaryMiningLocation_Name;', Count: 13 }] }
const dssSignals: JournalEvent = { ...fssSignals, event: 'SAASignalsFound', Genuses: [{ Genus: '$Codex_Ent_Bacterial_Genus_Name;', Genus_Localised: 'Bacterium' }] }
const allFound: JournalEvent = { timestamp: 't', event: 'FSSAllBodiesFound', SystemName: SYSTEM, SystemAddress: ID, Count: 24 }

let dispatcher: typeof import('@/modules/EliteDangerous/journal/journal.dispatcher')
let current: ReturnType<typeof import('@/modules/EliteDangerous/system/store/currentSystem.store').useCurrentSystemStore>

const play = (...events: JournalEvent[]) => dispatcher.dispatchJournalBatch({ sessionStart: false, live: true, events })

beforeEach(async () => {
  vi.resetModules()
  setActivePinia(createPinia())
  dispatcher = await import('@/modules/EliteDangerous/journal/journal.dispatcher')
  const { connectGameTextsToJournal } = await import('@/modules/EliteDangerous/gameTexts/journal/gameTexts.journal')
  connectGameTextsToJournal()
  const { connectCurrentSystemToJournal } = await import('./currentSystem.journal')
  connectCurrentSystemToJournal()
  current = (await import('@/modules/EliteDangerous/system/store/currentSystem.store')).useCurrentSystemStore()
})

describe('système courant depuis le journal', () => {
  it('remplit le système au fil du FSS puis du scan de surface, sans les ceintures', () => {
    play(jump, star, honk, belt, fssSignals, planet, dssSignals, allFound)
    expect(current.system).toMatchObject({ id64: ID, name: SYSTEM, bodyCount: 24, allBodiesFound: true })
    expect(current.system?.bodies.map(b => `${b.shortName} ${b.type} bio=${b.biologicalSignals} ${b.genera.map(g => g.label).join(',')}`))
      .toEqual(['A K bio=0 ', 'B 7 High metal content body bio=1 Bacterium'])
  })

  it('repart de zéro au saut suivant et ignore les scans d’un autre système', () => {
    play(jump, planet)
    play({ ...jump, StarSystem: 'Autre', SystemAddress: 5 }, planet)
    expect(current.system).toMatchObject({ name: 'Autre', bodies: [] })
  })

  it("connaît l'étoile d'arrivée dès le saut, ou par son scan après un saut de carrier", () => {
    const start: JournalEvent = { timestamp: 't', event: 'StartJump', JumpType: 'Hyperspace', StarSystem: SYSTEM, SystemAddress: ID, StarClass: 'A' }
    play(start, { timestamp: 't', event: 'StartJump', JumpType: 'Supercruise' }, jump)
    expect(arrivalStarClass(current.system)).toBe('A')
    play({ ...jump, event: 'CarrierJump', StarSystem: 'Autre', SystemAddress: 5 })
    expect(arrivalStarClass(current.system)).toBeNull()
    play({ ...star, SystemAddress: 5, BodyName: 'Autre B', BodyID: 2, DistanceFromArrivalLS: 900, StarType: 'M' }, { ...star, SystemAddress: 5, BodyName: 'Autre A' })
    expect(arrivalStarClass(current.system)).toBe('K')
  })

  it('ne prend pas pour une première découverte un astre balisé ou déjà cartographié', () => {
    play(jump, { ...star, ScanType: 'NavBeaconDetail', WasDiscovered: false }, { ...planet, WasDiscovered: false })
    expect(current.system?.bodies.map(b => b.wasDiscovered)).toEqual([null, null])
    expect(isFirstDiscovery(current.system)).toBe(false)
    play({ ...star, WasDiscovered: false })
    expect(isFirstDiscovery(current.system)).toBe(true)
  })
})

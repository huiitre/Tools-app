import { subscribeJournal } from '@/modules/EliteDangerous/journal/journal.dispatcher'
import type { JournalEvent } from '@/modules/EliteDangerous/journal/journal.types'
import { useExplorationStore } from '@/modules/EliteDangerous/exploration/store/exploration.store'

// Traduit scans, cartographies, ventes de données et morts en données de découverte : seul fichier de ce domaine à
// connaître leur format.

interface GameEvent extends JournalEvent {
  Odyssey?: boolean
}

interface SystemEvent extends JournalEvent {
  SystemAddress?: number
}

interface ScanEvent extends JournalEvent {
  SystemAddress?: number
  StarSystem?: string
  BodyID: number
  ScanType: string
  StarType?: string
  StellarMass?: number
  PlanetClass?: string
  TerraformState?: string
  MassEM?: number
  WasDiscovered?: boolean
  WasMapped?: boolean
}

interface DiscoveryEvent extends JournalEvent {
  SystemAddress?: number
  SystemName?: string
  BodyCount?: number
  Count?: number
}

interface MappingEvent extends JournalEvent {
  SystemAddress?: number
  BodyID: number
  BodyName: string
  ProbesUsed: number
  EfficiencyTarget: number
}

interface MultiSellEvent extends JournalEvent {
  Discovered: { SystemName: string }[]
}

// Ancienne forme de la vente (journaux des versions précédentes du jeu).
interface SellEvent extends JournalEvent {
  Systems: string[]
}

export function connectExplorationToJournal(): void {
  const exploration = useExplorationStore()
  const onGame = (event: JournalEvent) => {
    const game = event as GameEvent
    if (game.Odyssey !== undefined) exploration.setOdyssey(game.Odyssey)
  }
  const onArrival = (event: JournalEvent) => exploration.enterSystem((event as SystemEvent).SystemAddress ?? 0)

  subscribeJournal({
    onReset: () => exploration.reset(),
    handlers: {
      Fileheader: onGame,
      LoadGame: (event) => exploration.setOdyssey((event as GameEvent).Odyssey ?? false),
      Location: onArrival,
      FSDJump: onArrival,
      CarrierJump: onArrival,
      Scan: (event) => {
        const scan = event as ScanEvent
        exploration.recordScan({
          systemAddress: scan.SystemAddress ?? 0,
          systemName: scan.StarSystem ?? '',
          bodyId: scan.BodyID,
          scanType: scan.ScanType,
          starType: scan.StarType ?? null,
          stellarMass: scan.StellarMass ?? null,
          planetClass: scan.PlanetClass ?? null,
          terraformState: scan.TerraformState ?? null,
          massEm: scan.MassEM ?? null,
          wasDiscovered: scan.WasDiscovered ?? null,
          wasMapped: scan.WasMapped ?? null,
        })
      },
      FSSDiscoveryScan: (event) => {
        const discovery = event as DiscoveryEvent
        exploration.recordFssDiscovery(discovery.SystemAddress ?? 0, discovery.SystemName ?? '', discovery.BodyCount ?? 0)
      },
      FSSAllBodiesFound: (event) => {
        const found = event as DiscoveryEvent
        exploration.recordAllBodiesFound(found.SystemAddress ?? 0, found.SystemName ?? '', found.Count ?? 0)
      },
      SAAScanComplete: (event) => {
        const mapping = event as MappingEvent
        exploration.recordMapping({
          systemAddress: mapping.SystemAddress ?? 0,
          bodyId: mapping.BodyID,
          bodyName: mapping.BodyName,
          probesUsed: mapping.ProbesUsed,
          efficiencyTarget: mapping.EfficiencyTarget,
        })
      },
      MultiSellExplorationData: (event) => exploration.recordSale((event as MultiSellEvent).Discovered.map(system => system.SystemName)),
      SellExplorationData: (event) => exploration.recordSale((event as SellEvent).Systems),
      Died: () => exploration.recordDeath(),
    },
  })
}

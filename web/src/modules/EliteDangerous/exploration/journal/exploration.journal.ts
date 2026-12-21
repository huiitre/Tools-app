import { subscribeJournal } from '@/modules/EliteDangerous/journal/journal.dispatcher'
import type { JournalEvent } from '@/modules/EliteDangerous/journal/journal.types'
import { trustedWasDiscovered } from '@/modules/EliteDangerous/journal/journal.events'
import type { FileheaderEvent, FssAllBodiesFoundEvent, FssDiscoveryScanEvent, LoadGameEvent, MultiSellExplorationDataEvent, SaaScanCompleteEvent, ScanEvent, SellExplorationDataEvent, SystemArrivalEvent } from '@/modules/EliteDangerous/journal/journal.events'
import { useExplorationStore } from '@/modules/EliteDangerous/exploration/store/exploration.store'

// Traduit scans, cartographies, ventes de données et morts en données de découverte : seul fichier de ce domaine à
// connaître leur format.

// Ancienne forme de la vente (journaux des versions précédentes du jeu).
export function connectExplorationToJournal(): void {
  const exploration = useExplorationStore()
  const onGame = (event: JournalEvent) => {
    const game = event as FileheaderEvent
    if (game.Odyssey !== undefined) exploration.setOdyssey(game.Odyssey)
  }
  const onArrival = (event: JournalEvent) => exploration.enterSystem((event as SystemArrivalEvent).SystemAddress ?? 0)

  subscribeJournal({
    onReset: () => exploration.reset(),
    handlers: {
      Fileheader: onGame,
      LoadGame: (event) => exploration.setOdyssey((event as LoadGameEvent).Odyssey ?? false),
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
          wasDiscovered: trustedWasDiscovered(scan),
          wasMapped: scan.WasMapped ?? null,
        })
      },
      FSSDiscoveryScan: (event) => {
        const discovery = event as FssDiscoveryScanEvent
        exploration.recordFssDiscovery(discovery.SystemAddress ?? 0, discovery.SystemName ?? '', discovery.BodyCount ?? 0)
      },
      FSSAllBodiesFound: (event) => {
        const found = event as FssAllBodiesFoundEvent
        exploration.recordAllBodiesFound(found.SystemAddress ?? 0, found.SystemName ?? '', found.Count ?? 0)
      },
      SAAScanComplete: (event) => {
        const mapping = event as SaaScanCompleteEvent
        exploration.recordMapping({
          systemAddress: mapping.SystemAddress ?? 0,
          bodyId: mapping.BodyID,
          bodyName: mapping.BodyName,
          probesUsed: mapping.ProbesUsed,
          efficiencyTarget: mapping.EfficiencyTarget,
        })
      },
      MultiSellExplorationData: (event) => exploration.recordSale((event as MultiSellExplorationDataEvent).Discovered.map(system => system.SystemName)),
      SellExplorationData: (event) => exploration.recordSale((event as SellExplorationDataEvent).Systems),
      Died: () => exploration.recordDeath(),
    },
  })
}

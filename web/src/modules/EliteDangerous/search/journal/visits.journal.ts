import { subscribeJournal } from '@/modules/EliteDangerous/journal/journal.dispatcher'
import type { JournalEvent } from '@/modules/EliteDangerous/journal/journal.types'
import type { ScanEvent, ScanOrganicEvent, SystemArrivalEvent } from '@/modules/EliteDangerous/journal/journal.events'
import { useVisitsStore } from '../store/visits.store'

// Traduit arrivées, scans et prélèvements terminés en lieux déjà vus : seul fichier de ce domaine à connaître leur format.
export function connectVisitsToJournal(): void {
  const visits = useVisitsStore()
  const onArrival = (event: JournalEvent) => visits.recordArrival((event as SystemArrivalEvent).SystemAddress)

  subscribeJournal({
    onReset: () => visits.reset(),
    handlers: {
      Location: onArrival,
      FSDJump: onArrival,
      CarrierJump: onArrival,
      Scan: (event) => {
        const scan = event as ScanEvent
        visits.recordScan(scan.SystemAddress, scan.BodyID)
      },
      ScanOrganic: (event) => {
        const organic = event as ScanOrganicEvent
        if (organic.ScanType === 'Analyse') visits.recordSample(organic.SystemAddress, organic.Body)
      },
    },
  })
}

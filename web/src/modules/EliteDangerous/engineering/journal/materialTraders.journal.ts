import { subscribeJournal } from '@/modules/EliteDangerous/journal/journal.dispatcher'
import type { JournalEvent } from '@/modules/EliteDangerous/journal/journal.types'
import { useNavigationStore } from '@/modules/EliteDangerous/navigation/store/navigation.store'
import { useMaterialTradersStore } from '../store/materialTraders.store'

// Cherche les courtiers au lancement puis à chaque arrivée en direct, jamais pour les systèmes de l'historique relu.
// À brancher après la navigation, qui donne la position.
export function connectMaterialTradersToJournal(): void {
  const navigation = useNavigationStore()
  const traders = useMaterialTradersStore()
  const load = () => void traders.load(navigation.currentSystem)
  const onArrival = (_event: JournalEvent, live: boolean) => {
    if (live) load()
  }

  subscribeJournal({
    onReset: () => undefined,
    onHistoryLoaded: load,
    handlers: { Location: onArrival, FSDJump: onArrival, CarrierJump: onArrival },
  })
}

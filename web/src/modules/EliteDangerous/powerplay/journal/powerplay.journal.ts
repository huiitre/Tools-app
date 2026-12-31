import { subscribeJournal } from '@/modules/EliteDangerous/journal/journal.dispatcher'
import type { PowerplayDefectEvent, PowerplayEvent } from '@/modules/EliteDangerous/journal/journal.events'
import { usePledgeStore } from '../store/pledge.store'

// Traduit l'allégeance du journal : seul fichier de ce domaine à connaître son format.
export function connectPowerplayToJournal(): void {
  const pledge = usePledgeStore()

  subscribeJournal({
    onReset: () => pledge.setPower(null),
    handlers: {
      // Autre commandant : Powerplay n'est écrit ensuite que s'il a une Puissance.
      Commander: () => pledge.setPower(null),
      Powerplay: (event) => pledge.setPower((event as PowerplayEvent).Power),
      PowerplayJoin: (event) => pledge.setPower((event as PowerplayEvent).Power),
      PowerplayDefect: (event) => pledge.setPower((event as PowerplayDefectEvent).ToPower),
      PowerplayLeave: () => pledge.setPower(null),
    },
  })
}

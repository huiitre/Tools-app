import { subscribeJournal } from '@/modules/EliteDangerous/journal/journal.dispatcher'
import type { JournalEvent } from '@/modules/EliteDangerous/journal/journal.types'
import { useShipStore } from '@/modules/EliteDangerous/ship/store/ship.store'

// Traduit le journal et Status.json en état du vaisseau : seul fichier de ce domaine à connaître leur format.

interface StatusFile extends JournalEvent {
  // Absent hors du vaisseau (à pied, en SRV).
  Fuel?: { FuelMain: number; FuelReservoir: number }
}

interface LoadoutEvent extends JournalEvent {
  FuelCapacity: { Main: number; Reserve: number }
}

export function connectShipToJournal(): void {
  const ship = useShipStore()

  subscribeJournal({
    onReset: () => ship.reset(),
    handlers: {
      Loadout: (event) => ship.setFuelCapacity((event as LoadoutEvent).FuelCapacity.Main),
    },
    stateFiles: {
      'Status.json': (file) => {
        const fuel = (file as StatusFile).Fuel
        if (fuel) ship.updateFuel(fuel.FuelMain, fuel.FuelReservoir)
      },
    },
  })
}

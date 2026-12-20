import { subscribeJournal } from '@/modules/EliteDangerous/journal/journal.dispatcher'
import type { JournalEvent } from '@/modules/EliteDangerous/journal/journal.types'
import { useShipStore } from '@/modules/EliteDangerous/ship/store/ship.store'
import { shipTypeLabel } from '@/modules/EliteDangerous/ship/utils/shipNames'

// Traduit le journal et Status.json en état du vaisseau : seul fichier de ce domaine à connaître leur format.

interface StatusFile extends JournalEvent {
  // Absent hors du vaisseau (à pied, en SRV).
  Fuel?: { FuelMain: number; FuelReservoir: number }
}

interface LoadoutEvent extends JournalEvent {
  Ship: string
  ShipName?: string
  ShipIdent?: string
  Rebuy: number
  MaxJumpRange: number
  FuelCapacity: { Main: number; Reserve: number }
}

export function connectShipToJournal(): void {
  const ship = useShipStore()

  subscribeJournal({
    onReset: () => ship.reset(),
    handlers: {
      Loadout: (event) => {
        const loadout = event as LoadoutEvent
        ship.setFuelCapacity(loadout.FuelCapacity.Main)
        if (typeof loadout.Ship !== 'string') return
        ship.setInfo({
          type: shipTypeLabel(loadout.Ship),
          name: loadout.ShipName?.trim() || null,
          ident: loadout.ShipIdent?.trim() || null,
          rebuy: loadout.Rebuy,
          maxJumpRangeLy: loadout.MaxJumpRange,
        })
      },
    },
    stateFiles: {
      'Status.json': (file) => {
        const fuel = (file as StatusFile).Fuel
        if (fuel) ship.updateFuel(fuel.FuelMain, fuel.FuelReservoir)
      },
    },
  })
}

import { subscribeJournal } from '@/modules/EliteDangerous/journal/journal.dispatcher'
import type { JournalEvent } from '@/modules/EliteDangerous/journal/journal.types'
import type { CargoEvent, LoadoutEvent, StatusFile } from '@/modules/EliteDangerous/journal/journal.events'
import { stockLines } from '@/modules/EliteDangerous/journal/stockLines'
import { useShipStore } from '@/modules/EliteDangerous/ship/store/ship.store'
import { shipTypeLabel } from '@/modules/EliteDangerous/ship/utils/shipNames'

// Traduit le journal, Status.json et Cargo.json en état du vaisseau : seul fichier de ce domaine à connaître leur format.

export function connectShipToJournal(): void {
  const ship = useShipStore()

  subscribeJournal({
    onReset: () => ship.reset(),
    handlers: {
      Loadout: (event) => {
        const loadout = event as LoadoutEvent
        ship.setFuelCapacity(loadout.FuelCapacity.Main)
        if (typeof loadout.Ship !== 'string') return
        ship.setCargoCapacity(loadout.CargoCapacity)
        ship.setInfo({
          id: loadout.ShipID,
          type: shipTypeLabel(loadout.Ship),
          name: loadout.ShipName?.trim() || null,
          ident: loadout.ShipIdent?.trim() || null,
          rebuy: loadout.Rebuy,
          maxJumpRangeLy: loadout.MaxJumpRange,
        })
      },
      Cargo: readCargo,
    },
    stateFiles: {
      'Status.json': (file) => {
        const fuel = (file as StatusFile).Fuel
        if (fuel) ship.updateFuel(fuel.FuelMain, fuel.FuelReservoir)
      },
      'Cargo.json': readCargo,
    },
  })

  // Relevé sans contenu dans le journal : Cargo.json, écrit au même moment, le donne.
  function readCargo(event: JournalEvent) {
    const cargo = event as CargoEvent
    if (cargo.Vessel === 'Ship' && cargo.Inventory) ship.setCargo({ items: stockLines(cargo.Inventory), at: event.timestamp })
  }
}

import { subscribeJournal } from '@/modules/EliteDangerous/journal/journal.dispatcher'
import type { JournalEvent } from '@/modules/EliteDangerous/journal/journal.types'
import type {
  CargoEvent, LoadoutEvent, LoadoutModule, ShipSoldEvent, StatusFile, StoredShipsEvent,
} from '@/modules/EliteDangerous/journal/journal.events'
import { stockLines, symbolOf } from '@/modules/EliteDangerous/journal/stockLines'
import { useCommanderSyncStore } from '@/modules/EliteDangerous/commander/store/commanderSync.store'
import { useShipStore } from '@/modules/EliteDangerous/ship/store/ship.store'
import type { ShipModule } from '@/modules/EliteDangerous/ship/types/ship.types'
import { shipTypeLabel } from '@/modules/EliteDangerous/ship/utils/shipNames'

// Traduit le journal, Status.json et Cargo.json en état du vaisseau piloté et de la flotte : seul fichier de ce domaine à
// connaître leur format.

const toModule = (module: LoadoutModule): ShipModule => {
  const engineering = module.Engineering
  return {
    slot: module.Slot,
    item: symbolOf(module.Item),
    engineering: engineering
      ? {
          blueprintId: engineering.BlueprintID ?? null,
          blueprintName: engineering.BlueprintName,
          level: engineering.Level,
          quality: engineering.Quality,
          engineer: engineering.Engineer ?? null,
          engineerId: engineering.EngineerID ?? null,
          experimentalEffect: engineering.ExperimentalEffect ?? null,
          modifiers: (engineering.Modifiers ?? [])
            .filter(modifier => modifier.Value !== undefined)
            .map(modifier => ({
              label: modifier.Label,
              value: modifier.Value!,
              originalValue: modifier.OriginalValue ?? modifier.Value!,
              lessIsGood: modifier.LessIsGood === 1,
            })),
        }
      : null,
  }
}

export function connectShipToJournal(): void {
  const ship = useShipStore()
  const sync = useCommanderSyncStore()

  subscribeJournal({
    onReset: () => ship.reset(),
    handlers: {
      Loadout: (event) => {
        const loadout = event as LoadoutEvent
        ship.setFuelCapacity(loadout.FuelCapacity.Main)
        if (typeof loadout.Ship !== 'string') return
        const name = loadout.ShipName?.trim() || null
        const ident = loadout.ShipIdent?.trim() || null
        ship.setCargoCapacity(loadout.CargoCapacity)
        ship.setInfo({
          id: loadout.ShipID,
          type: shipTypeLabel(loadout.Ship),
          name,
          ident,
          rebuy: loadout.Rebuy,
          maxJumpRangeLy: loadout.MaxJumpRange,
        })
        if (!loadout.Modules) return
        sync.observe({
          ships: [{ shipId: loadout.ShipID, type: symbolOf(loadout.Ship), name, ident, modules: loadout.Modules.map(toModule), at: event.timestamp }],
        })
      },
      StoredShips: (event) => {
        const stored = event as StoredShipsEvent
        const ships = [...stored.ShipsHere, ...stored.ShipsRemote].map(candidate => ({
          shipId: candidate.ShipID,
          type: symbolOf(candidate.ShipType),
          name: candidate.Name?.trim() || null,
          ident: null,
          modules: null,
          at: event.timestamp,
        }))
        if (ships.length > 0) sync.observe({ ships })
      },
      ShipyardSell: readSale,
      ShipyardBuy: readSale,
      SellShipOnRebuy: readSale,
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
    if (cargo.Vessel !== 'Ship' || !cargo.Inventory) return
    ship.setCargo({ items: stockLines(cargo.Inventory), at: event.timestamp })
    sync.observe({ cargo: ship.cargo })
  }

  function readSale(event: JournalEvent) {
    const sale = event as ShipSoldEvent
    const shipId = sale.SellShipID ?? sale.SellShipId
    if (shipId !== undefined) sync.observe({ soldShips: [{ shipId, at: event.timestamp }] })
  }
}

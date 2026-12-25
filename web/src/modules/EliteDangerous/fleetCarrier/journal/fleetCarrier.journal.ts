import { subscribeJournal } from '@/modules/EliteDangerous/journal/journal.dispatcher'
import type { JournalEvent } from '@/modules/EliteDangerous/journal/journal.types'
import type {
  CargoTransferEvent,
  CarrierArrivalEvent,
  CarrierBankTransferEvent,
  CarrierDepositFuelEvent,
  CarrierEvent,
  CarrierFinanceEvent,
  CarrierJumpRequestEvent,
  CarrierLocationEvent,
  CarrierNameChangedEvent,
  CarrierStatsEvent,
  LoadoutEvent,
  MarketTradeEvent,
  ShipyardSwapEvent,
  ShipyardTransferEvent,
  StoredShipsEvent,
} from '@/modules/EliteDangerous/journal/journal.events'
import { useCommanderStore } from '@/modules/EliteDangerous/commander/store/commander.store'
import { useNavigationStore } from '@/modules/EliteDangerous/navigation/store/navigation.store'
import { useFleetCarrierStore } from '@/modules/EliteDangerous/fleetCarrier/store/fleetCarrier.store'
import type { CarrierObservation, CarrierShip } from '@/modules/EliteDangerous/fleetCarrier/types/fleetCarrier.types'

// Traduit les événements du journal en relevés du fleet carrier : seul fichier de ce domaine à connaître leur format.

const emptyObservation = (carrierId: number): CarrierObservation => ({
  carrierId, callsign: null, name: null, finance: null, fuel: null, status: null, position: null, ships: null, jump: null,
})

const tritiumWithin = (tonnes: number, cargo: number) => Math.min(Math.max(0, tonnes), cargo)

// Carrier d'escadron : même événements, mais ce n'est pas celui du commandant.
const isPersonal = (event: CarrierEvent) => event.CarrierType === undefined || event.CarrierType === 'FleetCarrier'

export function connectFleetCarrierToJournal(): void {
  const fleetCarrier = useFleetCarrierStore()
  const commanderStore = useCommanderStore()
  const navigation = useNavigationStore()
  // Dernier état lu, par commandant (FID).
  let observed = new Map<string, CarrierObservation>()
  // StoredShips ne donne pas toujours le nom d'un vaisseau ; Loadout l'a quand il est piloté.
  let shipNames = new Map<number, string>()

  const known = (): CarrierObservation | null => {
    const commander = commanderStore.commander
    return commander ? observed.get(commander.fid) ?? null : null
  }

  const update = (observation: CarrierObservation) => {
    const commander = commanderStore.commander
    if (!commander) return
    observed.set(commander.fid, observation)
    fleetCarrier.observe(commander.fid, commander.name, observation)
  }

  // Événement qui dit à qui est le carrier : il le fait connaître, ou remplace l'ancien.
  const observationOf = (event: CarrierEvent): CarrierObservation | null => {
    if (!isPersonal(event)) return null
    const current = known()
    return current?.carrierId === event.CarrierID ? current : emptyObservation(event.CarrierID)
  }

  // Événement possible aussi sur le carrier d'un autre (dépôt de tritium) : seulement le sien, déjà connu.
  const ownObservation = (event: CarrierEvent): CarrierObservation | null => {
    const current = known()
    return isPersonal(event) && current?.carrierId === event.CarrierID ? current : null
  }

  // Marchandise entrée dans la soute du carrier (négatif : sortie). Le relevé du jeu suivant recale le total.
  const moveCargo = (moves: { type: string; tonnes: number }[], at: string) => {
    const current = known()
    const status = current?.status
    if (!current || !status) return
    const total = moves.reduce((sum, move) => sum + move.tonnes, 0)
    const tritium = moves.filter(move => move.type.toLowerCase() === 'tritium').reduce((sum, move) => sum + move.tonnes, 0)
    const cargo = Math.max(0, status.cargo + total)
    update({
      ...current,
      status: { ...status, cargo, freeSpace: status.freeSpace - total, holdTritium: tritiumWithin((status.holdTritium ?? 0) + tritium, cargo), at },
    })
  }

  const toShip = (id: number, type: string, name: string | undefined, value: number | undefined): CarrierShip =>
    ({ shipId: id, type, name: name?.trim() || shipNames.get(id) || null, value: value ?? null })

  subscribeJournal({
    onReset: () => {
      observed = new Map()
      shipNames = new Map()
      fleetCarrier.resetObservations()
    },
    handlers: {
      CarrierStats: (event) => {
        const stats = event as CarrierStatsEvent
        const current = observationOf(stats)
        if (!current) return
        const at = stats.timestamp
        update({
          ...current,
          callsign: stats.Callsign,
          name: stats.Name,
          finance: { balance: stats.Finance.CarrierBalance, availableBalance: stats.Finance.AvailableBalance, at },
          fuel: { tonnes: stats.FuelLevel, at },
          status: {
            services: stats.Crew.map(crew => ({ role: crew.CrewRole, installed: crew.Activated, enabled: crew.Enabled ?? false })),
            totalCapacity: stats.SpaceUsage.TotalCapacity,
            freeSpace: stats.SpaceUsage.FreeSpace,
            cargo: stats.SpaceUsage.Cargo,
            holdTritium: tritiumWithin(current.status?.holdTritium ?? 0, stats.SpaceUsage.Cargo),
            reservedSpace: stats.SpaceUsage.CargoSpaceReserved,
            dockingAccess: stats.DockingAccess ?? null,
            pendingDecommission: stats.PendingDecommission,
            at,
          },
        })
      },
      CarrierFinance: (event) => {
        const finance = event as CarrierFinanceEvent
        const current = ownObservation(finance)
        if (current) update({ ...current, finance: { balance: finance.CarrierBalance, availableBalance: finance.AvailableBalance, at: finance.timestamp } })
      },
      CarrierBankTransfer: (event) => {
        const transfer = event as CarrierBankTransferEvent
        const current = ownObservation(transfer)
        if (!current) return
        const moved = (transfer.Deposit ?? 0) - (transfer.Withdraw ?? 0)
        const availableBalance = current.finance ? current.finance.availableBalance + moved : transfer.CarrierBalance
        update({ ...current, finance: { balance: transfer.CarrierBalance, availableBalance, at: transfer.timestamp } })
      },
      CarrierDepositFuel: (event) => {
        const deposit = event as CarrierDepositFuelEvent
        const current = ownObservation(deposit)
        if (current) update({ ...current, fuel: { tonnes: deposit.Total, at: deposit.timestamp } })
      },
      // Aussi écrit entre le vaisseau et un véhicule : seulement appontés sur son carrier.
      CargoTransfer: (event) => {
        if (navigation.dockedStation?.marketId !== known()?.carrierId) return
        const moves = (event as CargoTransferEvent).Transfers.map(({ Type, Count, Direction }) =>
          ({ type: Type, tonnes: Direction === 'tocarrier' ? Count : Direction === 'toship' ? -Count : 0 }))
        moveCargo(moves, event.timestamp)
      },
      MarketBuy: (event) => {
        const { MarketID, Type, Count, timestamp } = event as MarketTradeEvent
        if (MarketID === known()?.carrierId) moveCargo([{ type: Type, tonnes: -Count }], timestamp)
      },
      MarketSell: (event) => {
        const { MarketID, Type, Count, timestamp } = event as MarketTradeEvent
        if (MarketID === known()?.carrierId) moveCargo([{ type: Type, tonnes: Count }], timestamp)
      },
      CarrierNameChanged: (event) => {
        const renamed = event as CarrierNameChangedEvent
        const current = ownObservation(renamed)
        if (current) update({ ...current, callsign: renamed.Callsign, name: renamed.Name })
      },
      CarrierLocation: (event) => {
        const location = event as CarrierLocationEvent
        const current = observationOf(location)
        // Répété à chaque chargement de partie : la date reste celle de l'arrivée.
        if (!current || current.position?.systemAddress === location.SystemAddress) return
        update({ ...current, position: { systemAddress: location.SystemAddress, systemName: location.StarSystem, x: null, y: null, z: null, at: location.timestamp } })
      },
      CarrierJumpRequest: (event) => {
        const request = event as CarrierJumpRequestEvent
        const current = observationOf(request)
        if (!current || !request.DepartureTime) return
        update({
          ...current,
          jump: {
            systemAddress: request.SystemAddress,
            systemName: request.SystemName,
            bodyName: request.Body ?? null,
            departsAt: request.DepartureTime,
            cancelled: false,
            arrivedAt: null,
            at: request.timestamp,
          },
        })
      },
      CarrierJump: (event) => {
        const arrival = event as CarrierArrivalEvent
        const current = known()
        // À bord du carrier d'un autre : la destination ou l'identifiant ne correspond pas.
        if (!current?.jump || current.jump.cancelled || current.jump.systemAddress !== arrival.SystemAddress) return
        if (arrival.MarketID !== undefined && arrival.MarketID !== current.carrierId) return
        update({ ...current, jump: { ...current.jump, arrivedAt: arrival.timestamp, at: arrival.timestamp } })
      },
      CarrierJumpCancelled: (event) => {
        const current = ownObservation(event as CarrierEvent)
        if (current?.jump) update({ ...current, jump: { ...current.jump, cancelled: true, at: event.timestamp } })
      },
      Loadout: (event) => {
        const loadout = event as LoadoutEvent
        const name = loadout.ShipName?.trim()
        if (name) shipNames.set(loadout.ShipID, name)
      },
      StoredShips: (event) => {
        const stored = event as StoredShipsEvent
        const current = known()
        if (!current) return
        const here = stored.MarketID === current.carrierId ? stored.ShipsHere : []
        const arriving = current.ships?.ships ?? []
        const remote = stored.ShipsRemote.filter(ship =>
          ship.ShipMarketID === current.carrierId || (ship.InTransit && arriving.some(item => item.shipId === ship.ShipID)))
        const ships = [...here, ...remote].map(ship => toShip(ship.ShipID, ship.ShipType, ship.Name, ship.Value))
        update({ ...current, ships: { ships, at: stored.timestamp } })
      },
      ShipyardTransfer: (event) => {
        const transfer = event as ShipyardTransferEvent
        const current = known()
        if (!current?.ships) return
        const ships = current.ships.ships.filter(ship => ship.shipId !== transfer.ShipID)
        if (transfer.MarketID === current.carrierId) ships.push(toShip(transfer.ShipID, transfer.ShipType, undefined, undefined))
        update({ ...current, ships: { ships, at: transfer.timestamp } })
      },
      ShipyardSwap: (event: JournalEvent) => {
        const swap = event as ShipyardSwapEvent
        const current = known()
        if (!current?.ships || swap.MarketID !== current.carrierId) return
        const ships = current.ships.ships.filter(ship => ship.shipId !== swap.ShipID && ship.shipId !== swap.StoreShipID)
        if (swap.StoreShipID !== undefined && swap.StoreOldShip) ships.push(toShip(swap.StoreShipID, swap.StoreOldShip, undefined, undefined))
        update({ ...current, ships: { ships, at: swap.timestamp } })
      },
    },
  })
}

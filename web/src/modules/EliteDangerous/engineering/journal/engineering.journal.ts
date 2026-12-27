import { subscribeJournal } from '@/modules/EliteDangerous/journal/journal.dispatcher'
import type {
  CargoEvent,
  EngineerContributionEvent,
  EngineerProgressEntry,
  EngineerProgressEvent,
  LoadoutEvent,
  LoadoutModule,
  MaterialChangeEvent,
  MaterialListEvent,
  MaterialsEvent,
  MaterialTradeEvent,
  NamedCount,
  ShipLockerEvent,
  ShipSoldEvent,
  StoredShipsEvent,
} from '@/modules/EliteDangerous/journal/journal.events'
import type { JournalEvent } from '@/modules/EliteDangerous/journal/journal.types'
import { stockLines } from '@/modules/EliteDangerous/journal/stockLines'
import { useCommanderStore } from '@/modules/EliteDangerous/commander/store/commander.store'
import { useEngineeringStore } from '@/modules/EliteDangerous/engineering/store/engineering.store'
import type {
  EngineerStanding,
  EngineeringObservation,
  ShipModule,
} from '@/modules/EliteDangerous/engineering/types/engineering.types'

// Traduit le journal en état d'ingénierie (stocks, ingénieurs, équipement) : seul fichier de ce domaine à connaître
// son format. Le stock de matériaux part du relevé complet (Materials, à chaque chargement) puis suit chaque gain et
// chaque dépense.

interface CommanderJournal {
  materials: Map<string, number>
  engineers: Map<number, EngineerStanding>
}

const symbol = (name: string) => name.toLowerCase()

const standing = (entry: EngineerProgressEntry): EngineerStanding => ({
  engineerId: entry.EngineerID,
  name: entry.Engineer,
  progress: entry.Progress,
  rank: entry.Rank ?? null,
  rankProgress: entry.RankProgress ?? null,
})

const toModule = (module: LoadoutModule): ShipModule => {
  const engineering = module.Engineering
  return {
    slot: module.Slot,
    item: symbol(module.Item),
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

export function connectEngineeringToJournal(): void {
  const engineering = useEngineeringStore()
  const commanderStore = useCommanderStore()
  let journals = new Map<string, CommanderJournal>()

  const current = (): { fid: string; name: string; journal: CommanderJournal } | null => {
    const commander = commanderStore.commander
    if (!commander) return null
    if (!journals.has(commander.fid)) journals.set(commander.fid, { materials: new Map(), engineers: new Map() })
    return { fid: commander.fid, name: commander.name, journal: journals.get(commander.fid)! }
  }

  const send = (seen: Partial<EngineeringObservation>) => {
    const commander = current()
    if (commander) engineering.observe(commander.fid, commander.name, seen)
  }

  const sendMaterials = (at: string) => {
    const commander = current()
    if (!commander) return
    const items = [...commander.journal.materials].map(([key, count]) => ({ symbol: key, count }))
    engineering.observe(commander.fid, commander.name, { materials: { items, at } })
  }

  // Gain ou dépense : jamais sous zéro, une dépense d'un objet hors matériaux (marchandise) ne touche à rien.
  const change = (event: JournalEvent, name: string | undefined, delta: number) => {
    const commander = current()
    if (!commander || !name) return
    const key = symbol(name)
    const known = commander.journal.materials.get(key)
    if (known === undefined && delta < 0) return
    commander.journal.materials.set(key, Math.max(0, (known ?? 0) + delta))
    sendMaterials(event.timestamp)
  }

  const spend = (event: JournalEvent, items: NamedCount[] | undefined) => {
    for (const item of items ?? []) change(event, item.Name, -item.Count)
  }

  subscribeJournal({
    onReset: () => {
      journals = new Map()
      engineering.resetObservations()
    },
    handlers: {
      Materials: (event) => {
        const materials = event as MaterialsEvent
        const commander = current()
        if (!commander) return
        commander.journal.materials = new Map(
          [...stockLines(materials.Raw), ...stockLines(materials.Manufactured), ...stockLines(materials.Encoded)].map(line => [line.symbol, line.count]))
        sendMaterials(event.timestamp)
      },
      MaterialCollected: (event) => change(event, (event as MaterialChangeEvent).Name, (event as MaterialChangeEvent).Count),
      MaterialDiscarded: (event) => change(event, (event as MaterialChangeEvent).Name, -(event as MaterialChangeEvent).Count),
      ScientificResearch: (event) => change(event, (event as MaterialChangeEvent).Name, -(event as MaterialChangeEvent).Count),
      MaterialTrade: (event) => {
        const trade = event as MaterialTradeEvent
        change(event, trade.Paid.Material, -trade.Paid.Quantity)
        change(event, trade.Received.Material, trade.Received.Quantity)
      },
      EngineerCraft: (event) => spend(event, (event as MaterialListEvent).Ingredients),
      Synthesis: (event) => spend(event, (event as MaterialListEvent).Materials),
      TechnologyBroker: (event) => spend(event, (event as MaterialListEvent).Materials),
      MissionCompleted: (event) => {
        for (const reward of (event as MaterialListEvent).MaterialsReward ?? []) change(event, reward.Name, reward.Count)
      },
      EngineerContribution: (event) => {
        const contribution = event as EngineerContributionEvent
        if (contribution.Type === 'Materials') change(event, contribution.Material, -contribution.Quantity)
      },
      EngineerProgress: (event) => {
        const progress = event as EngineerProgressEvent
        const commander = current()
        if (!commander) return
        if (progress.Engineers) {
          commander.journal.engineers = new Map(progress.Engineers.map(entry => [entry.EngineerID, standing(entry)]))
        } else if (progress.EngineerID !== undefined && progress.Engineer && progress.Progress) {
          const previous = commander.journal.engineers.get(progress.EngineerID)
          const updated = standing(progress as EngineerProgressEntry)
          // Un changement de progression seul ne redonne pas le rang : garder celui connu.
          commander.journal.engineers.set(progress.EngineerID, {
            ...updated,
            rank: updated.rank ?? previous?.rank ?? null,
            rankProgress: updated.rankProgress ?? previous?.rankProgress ?? null,
          })
        } else {
          return
        }
        send({ engineers: { engineers: [...commander.journal.engineers.values()], at: event.timestamp } })
      },
      Cargo: sendCargo,
      ShipLocker: sendShipLocker,
      Loadout: (event) => {
        const loadout = event as LoadoutEvent
        if (typeof loadout.Ship !== 'string' || !loadout.Modules) return
        send({
          ships: [{
            shipId: loadout.ShipID,
            type: symbol(loadout.Ship),
            name: loadout.ShipName?.trim() || null,
            ident: loadout.ShipIdent?.trim() || null,
            modules: loadout.Modules.map(toModule),
            at: event.timestamp,
          }],
        })
      },
      StoredShips: (event) => {
        const stored = event as StoredShipsEvent
        const ships = [...stored.ShipsHere, ...stored.ShipsRemote].map(ship => ({
          shipId: ship.ShipID,
          type: symbol(ship.ShipType),
          name: ship.Name?.trim() || null,
          ident: null,
          modules: null,
          at: event.timestamp,
        }))
        if (ships.length > 0) send({ ships })
      },
      ShipyardSell: (event) => sold(event),
      ShipyardBuy: (event) => sold(event),
      SellShipOnRebuy: (event) => sold(event),
    },
    // Le journal donne souvent le relevé sans son contenu, toujours présent dans ces fichiers.
    stateFiles: {
      'Cargo.json': sendCargo,
      'ShipLocker.json': sendShipLocker,
    },
  })

  function sendCargo(event: JournalEvent) {
    const cargo = event as CargoEvent
    if (cargo.Vessel === 'Ship' && cargo.Inventory) send({ cargo: { items: stockLines(cargo.Inventory), at: event.timestamp } })
  }

  function sendShipLocker(event: JournalEvent) {
    const locker = event as ShipLockerEvent
    if (!locker.Items) return
    send({
      shipLocker: {
        items: stockLines(locker.Items),
        components: stockLines(locker.Components),
        consumables: stockLines(locker.Consumables),
        data: stockLines(locker.Data),
        at: event.timestamp,
      },
    })
  }

  function sold(event: JournalEvent) {
    const sale = event as ShipSoldEvent
    const shipId = sale.SellShipID ?? sale.SellShipId
    if (shipId !== undefined) send({ soldShips: [{ shipId, at: event.timestamp }] })
  }
}

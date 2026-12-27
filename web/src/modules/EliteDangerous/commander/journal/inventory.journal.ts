import { subscribeJournal } from '@/modules/EliteDangerous/journal/journal.dispatcher'
import type {
  EngineerContributionEvent,
  MaterialChangeEvent,
  MaterialListEvent,
  MaterialsEvent,
  MaterialTradeEvent,
  NamedCount,
  ShipLockerEvent,
} from '@/modules/EliteDangerous/journal/journal.events'
import type { JournalEvent } from '@/modules/EliteDangerous/journal/journal.types'
import { stockLines, symbolOf } from '@/modules/EliteDangerous/journal/stockLines'
import { useCommanderSyncStore } from '../store/commanderSync.store'
import { useInventoryStore } from '../store/inventory.store'

// Traduit le journal et ShipLocker.json en inventaire du commandant : relevé complet des matériaux à chaque chargement
// (Materials), puis chaque gain et chaque dépense.
export function connectInventoryToJournal(): void {
  const inventory = useInventoryStore()
  const sync = useCommanderSyncStore()

  const change = (event: JournalEvent, name: string | undefined, delta: number) => {
    if (!name) return
    const before = inventory.materials
    inventory.changeMaterial(symbolOf(name), delta, event.timestamp)
    if (inventory.materials !== before) sync.observe({ materials: inventory.materials })
  }

  const spend = (event: JournalEvent, items: NamedCount[] | undefined) => {
    for (const item of items ?? []) change(event, item.Name, -item.Count)
  }

  subscribeJournal({
    onReset: () => inventory.reset(),
    handlers: {
      Materials: (event) => {
        const { Raw, Manufactured, Encoded } = event as MaterialsEvent
        inventory.setMaterials({ items: [...stockLines(Raw), ...stockLines(Manufactured), ...stockLines(Encoded)], at: event.timestamp })
        sync.observe({ materials: inventory.materials })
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
      ShipLocker: readShipLocker,
    },
    stateFiles: { 'ShipLocker.json': readShipLocker },
  })

  // Relevé sans contenu dans le journal : ShipLocker.json, écrit au même moment, le donne.
  function readShipLocker(event: JournalEvent) {
    const locker = event as ShipLockerEvent
    if (!locker.Items) return
    inventory.setShipLocker({
      items: stockLines(locker.Items),
      components: stockLines(locker.Components),
      consumables: stockLines(locker.Consumables),
      data: stockLines(locker.Data),
      at: event.timestamp,
    })
    sync.observe({ shipLocker: inventory.shipLocker })
  }
}

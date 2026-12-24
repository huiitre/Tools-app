import { subscribeJournal } from '@/modules/EliteDangerous/journal/journal.dispatcher'
import type { FileheaderEvent } from '@/modules/EliteDangerous/journal/journal.events'
import type { JournalEvent } from '@/modules/EliteDangerous/journal/journal.types'
import { useFrenchNamesStore } from '../store/frenchNames.store'

// Relève au passage le nom français de chaque objet et module cité par le journal, relecture du démarrage comprise.

// Événements qui citent des objets ; les autres (messages des joueurs, signaux…) ne sont jamais lus ici.
const EVENTS = [
  // Matériaux
  'Materials', 'MaterialCollected', 'MaterialDiscovered', 'MaterialDiscarded', 'MaterialTrade', 'Scan', 'ScientificResearch',
  'EngineerCraft', 'EngineerContribution', 'Synthesis', 'TechnologyBroker', 'MissionAccepted', 'MissionCompleted',
  // Marchandises
  'Cargo', 'CollectCargo', 'EjectCargo', 'CargoTransfer', 'CargoDepot', 'MarketBuy', 'MarketSell', 'MiningRefined',
  'ProspectedAsteroid', 'SAASignalsFound', 'SearchAndRescue', 'CarrierTradeOrder',
  // Modules
  'ModuleBuy', 'ModuleBuyAndStore', 'ModuleSell', 'ModuleSellRemote', 'ModuleStore', 'ModuleRetrieve', 'ModuleSwap',
  'MassModuleStore', 'StoredModules', 'FetchRemoteModule',
  // Objets à pied
  'ShipLocker', 'Backpack', 'BackpackChange', 'CollectItems', 'DropItems', 'UseConsumable', 'BuyMicroResources',
  'SellMicroResources', 'TradeMicroResources', 'TransferMicroResources', 'DeliverPowerMicroResources', 'UpgradeSuit', 'UpgradeWeapon',
]
const STATE_FILES = ['Market.json', 'Cargo.json', 'ShipLocker.json', 'Backpack.json']
const SUFFIX = '_Localised'

// « $Gold_Name; » et « gold » désignent le même objet.
const symbolOf = (raw: string) => raw.toLowerCase().replace(/^\$/, '').replace(/(_name)?;$/, '')

// Le jeu écrit la traduction à côté du champ : « Name » et « Name_Localised », à n'importe quelle profondeur.
export function frenchNamesIn(value: unknown): Map<string, string> {
  const names = new Map<string, string>()
  const visit = (node: unknown) => {
    if (typeof node !== 'object' || node === null) return
    const fields = node as Record<string, unknown>
    for (const [field, content] of Object.entries(fields)) {
      if (!field.endsWith(SUFFIX)) {
        visit(content)
        continue
      }
      const raw = fields[field.slice(0, -SUFFIX.length)]
      // « $… » : le jeu n'a pas trouvé de traduction.
      if (typeof raw === 'string' && typeof content === 'string' && content.trim() !== '' && !content.startsWith('$')) {
        names.set(symbolOf(raw), content.trim())
      }
    }
  }
  visit(value)
  return names
}

export function connectFrenchNamesToJournal() {
  const store = useFrenchNamesStore()
  // Langue du jeu, écrite en tête de chaque journal ; null tant qu'aucun n'est lu.
  let french: boolean | null = null
  // Fichiers d'état arrivés avant le premier journal.
  let waiting: JournalEvent[] = []

  const learn = (event: JournalEvent) => {
    for (const [symbol, name] of frenchNamesIn(event)) store.see(symbol, name)
  }

  const read = (event: JournalEvent) => {
    if (french === null) waiting.push(event)
    else if (french) learn(event)
  }

  subscribeJournal({
    onReset: () => {
      french = null
      waiting = []
    },
    handlers: {
      ...Object.fromEntries(EVENTS.map(name => [name, read])),
      Fileheader: (event) => {
        french = (event as FileheaderEvent).language?.startsWith('French') ?? false
      },
    },
    stateFiles: Object.fromEntries(STATE_FILES.map(name => [name, read])),
    // Les fichiers d'état sont ceux de la dernière partie, donc du dernier journal relu.
    onHistoryLoaded: () => {
      if (french) waiting.forEach(learn)
      waiting = []
    },
  })
}

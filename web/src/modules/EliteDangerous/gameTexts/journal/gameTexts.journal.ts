import { bareSymbolOf } from '@/modules/EliteDangerous/journal/stockLines'
import { subscribeJournal } from '@/modules/EliteDangerous/journal/journal.dispatcher'
import type { FileheaderEvent } from '@/modules/EliteDangerous/journal/journal.events'
import type { JournalEvent } from '@/modules/EliteDangerous/journal/journal.types'
import { gameText, setGameTexts } from '../gameText'
import { useGameTextsStore } from '../store/gameTexts.store'

// Seul endroit qui lit les traductions du journal : il relève celles de tout code cité, relecture du démarrage comprise.
// Les autres adaptateurs demandent le texte à gameText.ts. Une nouvelle sorte de texte = ses événements ajoutés à EVENTS.

// Événements qui citent des objets, des effets ou des espèces ; les autres (messages des joueurs, signaux…) ne sont jamais lus ici.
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
  // Effets expérimentaux posés
  'Loadout',
  // Exobiologie
  'ScanOrganic', 'SellOrganicData',
  // Objets à pied
  'ShipLocker', 'Backpack', 'BackpackChange', 'CollectItems', 'DropItems', 'UseConsumable', 'BuyMicroResources',
  'SellMicroResources', 'TradeMicroResources', 'TransferMicroResources', 'DeliverPowerMicroResources', 'UpgradeSuit', 'UpgradeWeapon',
]
const STATE_FILES = ['Market.json', 'Cargo.json', 'ShipLocker.json', 'Backpack.json']
const SUFFIX = '_Localised'

// Le jeu écrit la traduction à côté du champ : « Name » et « Name_Localised », à n'importe quelle profondeur.
export function translationsIn(value: unknown): Map<string, string> {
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
        names.set(bareSymbolOf(raw), content.trim())
      }
    }
  }
  visit(value)
  return names
}

export function connectGameTextsToJournal() {
  const store = useGameTextsStore()
  // Langue du jeu, écrite en tête de chaque journal ; null tant qu'aucun n'est lu.
  let french: boolean | null = null
  // Fichiers d'état arrivés avant le premier journal.
  let waiting: Map<string, string>[] = []

  const learn = (texts: Map<string, string>) => {
    for (const [key, text] of texts) store.see(key, text)
  }

  const read = (event: JournalEvent) => {
    const texts = translationsIn(event)
    // Affichable aussitôt ; un jeu dans une autre langue ne remplace pas un texte déjà connu.
    setGameTexts(Object.fromEntries([...texts].filter(([key]) => french || gameText(key) === null)))
    if (french === null) waiting.push(texts)
    else if (french) learn(texts)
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

import { createPinia, setActivePinia } from 'pinia'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { JournalEvent } from '@/modules/EliteDangerous/journal/journal.types'

const learnFrenchNames = vi.fn(async (names: unknown[]) => ({ data: { learned: names.length } }))
vi.mock('../fetch/frenchNames.fetch', () => ({ learnFrenchNames }))
vi.mock('@/modules/Auth/auth.store', () => ({ useAuthStore: () => ({ hasModuleAccess: () => true }) }))

const event = (name: string, fields: Record<string, unknown>): JournalEvent => ({ timestamp: 't', event: name, ...fields })
const header = (language: string) => event('Fileheader', { language })
const iron = event('Scan', { Materials: [{ Name: 'iron', Name_Localised: 'Fer', Percent: 20 }] })

let dispatcher: typeof import('@/modules/EliteDangerous/journal/journal.dispatcher')

beforeEach(async () => {
  vi.useFakeTimers()
  vi.resetModules()
  learnFrenchNames.mockClear()
  setActivePinia(createPinia())
  dispatcher = await import('@/modules/EliteDangerous/journal/journal.dispatcher')
  const { connectFrenchNamesToJournal } = await import('./frenchNames.journal')
  connectFrenchNamesToJournal()
})

const start = (...events: JournalEvent[]) => dispatcher.dispatchJournalBatch({ sessionStart: true, live: false, events })
const live = (...events: JournalEvent[]) => dispatcher.dispatchJournalBatch({ sessionStart: false, live: true, events })
const sent = async () => {
  await vi.advanceTimersByTimeAsync(1000)
  return learnFrenchNames.mock.calls.flatMap(call => call[0])
}

describe('noms français du journal', () => {
  it('relève tous les objets, quelle que soit leur écriture, sans les textes non traduits', async () => {
    const { frenchNamesIn } = await import('./frenchNames.journal')
    expect([...frenchNamesIn({
      BuyItem: '$int_shieldgenerator_size6_class5_name;', BuyItem_Localised: 'Générateur de bouclier',
      Paid: { Material: 'Sulphur', Material_Localised: 'Soufre' },
      Items: [{ Name: '$Gold_Name;', Name_Localised: 'Or' }, { Name: 'int_x', Name_Localised: '$Int_X_Name;' }, { Name: 'zinc' }],
    })]).toEqual([['int_shieldgenerator_size6_class5', 'Générateur de bouclier'], ['sulphur', 'Soufre'], ['gold', 'Or']])
  })

  it('envoie une seule fois chaque nom, relecture puis direct', async () => {
    start(header('French/FR'), iron, iron)
    expect(await sent()).toEqual([{ symbol: 'iron', name: 'Fer' }])
    live(iron, event('MaterialCollected', { Name: 'nickel', Name_Localised: 'Nickel natif' }))
    expect(await sent()).toEqual([{ symbol: 'iron', name: 'Fer' }, { symbol: 'nickel', name: 'Nickel natif' }])
  })

  it('ne garde rien d’un jeu dans une autre langue ni des messages', async () => {
    start(header('German/DE'), iron)
    live(header('French/FR'), event('ReceiveText', { Message: 'gold', Message_Localised: 'Salut' }))
    expect(await sent()).toEqual([])
  })

  it('attend la langue pour un fichier d’état arrivé avant le journal', async () => {
    dispatcher.dispatchGameStateFile({ name: 'Market.json', content: event('Market', { Items: [{ Name: '$gold_name;', Name_Localised: 'Or' }] }) })
    start(header('French/FR'))
    expect(await sent()).toEqual([{ symbol: 'gold', name: 'Or' }])
  })

  it('renvoie un nom après un échec', async () => {
    vi.spyOn(console, 'warn').mockImplementation(() => {})
    learnFrenchNames.mockRejectedValueOnce(new Error('réseau'))
    start(header('French/FR'), iron)
    await sent()
    live(iron)
    await sent()
    expect(learnFrenchNames).toHaveBeenCalledTimes(2)
  })
})

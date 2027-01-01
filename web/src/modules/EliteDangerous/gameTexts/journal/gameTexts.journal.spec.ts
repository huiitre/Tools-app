import { createPinia, setActivePinia } from 'pinia'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { JournalEvent } from '@/modules/EliteDangerous/journal/journal.types'

const learnGameTexts = vi.fn(async (_language: string, texts: unknown[]) => ({ data: { learned: texts.length } }))
vi.mock('../fetch/gameTexts.fetch', () => ({ learnGameTexts }))
vi.mock('@/modules/Auth/auth.store', () => ({ useAuthStore: () => ({ hasModuleAccess: () => true }) }))

const event = (name: string, fields: Record<string, unknown>): JournalEvent => ({ timestamp: 't', event: name, ...fields })
const header = (language: string) => event('Fileheader', { language })
const iron = event('Scan', { Materials: [{ Name: 'iron', Name_Localised: 'Fer', Percent: 20 }] })

let dispatcher: typeof import('@/modules/EliteDangerous/journal/journal.dispatcher')

beforeEach(async () => {
  vi.useFakeTimers()
  vi.resetModules()
  learnGameTexts.mockClear()
  setActivePinia(createPinia())
  dispatcher = await import('@/modules/EliteDangerous/journal/journal.dispatcher')
  const { connectGameTextsToJournal } = await import('./gameTexts.journal')
  connectGameTextsToJournal()
})

const start = (...events: JournalEvent[]) => dispatcher.dispatchJournalBatch({ sessionStart: true, live: false, events })
const live = (...events: JournalEvent[]) => dispatcher.dispatchJournalBatch({ sessionStart: false, live: true, events })
const sent = async () => {
  await vi.advanceTimersByTimeAsync(1000)
  return learnGameTexts.mock.calls.flatMap(call => call[1])
}

describe('textes du jeu dans le journal', () => {
  it('relève tous les objets, quelle que soit leur écriture, sans les textes non traduits', async () => {
    const { translationsIn } = await import('./gameTexts.journal')
    expect([...translationsIn({
      BuyItem: '$int_shieldgenerator_size6_class5_name;', BuyItem_Localised: 'Générateur de bouclier',
      Paid: { Material: 'Sulphur', Material_Localised: 'Soufre' },
      Items: [{ Name: '$Gold_Name;', Name_Localised: 'Or' }, { Name: 'int_x', Name_Localised: '$Int_X_Name;' }, { Name: 'zinc' }],
    })]).toEqual([['int_shieldgenerator_size6_class5', 'Générateur de bouclier'], ['sulphur', 'Soufre'], ['gold', 'Or']])
  })

  it('envoie une seule fois chaque nom, relecture puis direct', async () => {
    start(header('French/FR'), iron, iron)
    expect(await sent()).toEqual([{ key: 'iron', text: 'Fer' }])
    live(iron, event('MaterialCollected', { Name: 'nickel', Name_Localised: 'Nickel natif' }))
    expect(await sent()).toEqual([{ key: 'iron', text: 'Fer' }, { key: 'nickel', text: 'Nickel natif' }])
  })

  it('ne garde rien d’un jeu dans une autre langue ni des messages', async () => {
    start(header('German/DE'), iron)
    live(header('French/FR'), event('ReceiveText', { Message: 'gold', Message_Localised: 'Salut' }))
    expect(await sent()).toEqual([])
  })

  it('attend la langue pour un fichier d’état arrivé avant le journal', async () => {
    dispatcher.dispatchGameStateFile({ name: 'Market.json', content: event('Market', { Items: [{ Name: '$gold_name;', Name_Localised: 'Or' }] }) })
    start(header('French/FR'))
    expect(await sent()).toEqual([{ key: 'gold', text: 'Or' }])
  })

  it('renvoie un nom après un échec', async () => {
    vi.spyOn(console, 'warn').mockImplementation(() => {})
    learnGameTexts.mockRejectedValueOnce(new Error('réseau'))
    start(header('French/FR'), iron)
    await sent()
    live(iron)
    await sent()
    expect(learnGameTexts).toHaveBeenCalledTimes(2)
  })

  it('donne aussitôt le nom des effets et des espèces, même si le jeu est dans une autre langue', async () => {
    const { gameText } = await import('../gameText')
    start(header('English/UK'), event('EngineerCraft', { ExperimentalEffect: 'special_fsd_heavy', ExperimentalEffect_Localised: 'Mass Manager' }))
    live(event('ScanOrganic', { Species: '$Codex_Ent_Stratum_07_Name;', Species_Localised: 'Stratum Tectonicas' }))
    expect(gameText('special_fsd_heavy')).toBe('Mass Manager')
    expect(gameText('$Codex_Ent_Stratum_07_Name;')).toBe('Stratum Tectonicas')
    expect(gameText('inconnu')).toBeNull()
    expect(await sent()).toEqual([])
  })
})

import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import type { JournalEvent } from '@/modules/EliteDangerous/journal/journal.types'

const recordSamples = vi.fn().mockResolvedValue({ data: { inserted: 0 } })
const recordSales = vi.fn().mockResolvedValue({ data: { inserted: 0 } })
const recordDeaths = vi.fn().mockResolvedValue({ data: { inserted: 0 } })
vi.mock('@/modules/EliteDangerous/exobiology/fetch/exobiology.fetch', () => ({ recordSamples, recordSales, recordDeaths }))
vi.mock('@/modules/Auth/auth.store', () => ({ useAuthStore: () => ({ hasModuleAccess: () => true }) }))

// Événements du journal réel (10/06/2026), réduits aux champs utiles.
const commander: JournalEvent = { timestamp: '2026-06-10T18:00:00Z', event: 'Commander', FID: 'F386967', Name: 'huiitre' }
const organic = (scanType: string, timestamp: string): JournalEvent => ({
  timestamp, event: 'ScanOrganic', ScanType: scanType,
  Genus: '$Codex_Ent_Stratum_Genus_Name;', Genus_Localised: 'Stratum',
  Species: '$Codex_Ent_Stratum_07_Name;', Species_Localised: 'Stratum Tectonicas',
  Variant: '$Codex_Ent_Stratum_07_M_Name;', Variant_Localised: 'Stratum Tectonicas - Vert',
  WasLogged: false, SystemAddress: 7252723115753, Body: 10,
})
const bio = { Genus: '$Codex_Ent_Stratum_Genus_Name;', Species: '$Codex_Ent_Stratum_07_Name;', Species_Localised: 'Stratum Tectonicas', Variant: '$Codex_Ent_Stratum_07_K_Name;', Variant_Localised: 'Stratum Tectonicas - Vert clair', Value: 19010800, Bonus: 0 }
const sale: JournalEvent = { timestamp: '2026-06-11T18:09:09Z', event: 'SellOrganicData', MarketID: 4268656643, BioData: [bio, bio] }
const died: JournalEvent = { timestamp: '2026-06-12T10:00:00Z', event: 'Died' }

let dispatcher: typeof import('@/modules/EliteDangerous/journal/journal.dispatcher')
const play = (events: JournalEvent[]) => dispatcher.dispatchJournalBatch({ sessionStart: false, live: false, events })

beforeEach(async () => {
  vi.useFakeTimers()
  vi.resetModules()
  vi.clearAllMocks()
  setActivePinia(createPinia())
  dispatcher = await import('@/modules/EliteDangerous/journal/journal.dispatcher')
  const { connectGameTextsToJournal } = await import('@/modules/EliteDangerous/gameTexts/journal/gameTexts.journal')
  connectGameTextsToJournal()
  // Comme dans l'application : le commandant est lu par son propre domaine.
  const { connectCommanderToJournal } = await import('@/modules/EliteDangerous/commander/journal/commander.journal')
  connectCommanderToJournal()
  const { connectSamplingToJournal } = await import('./sampling.journal')
  connectSamplingToJournal()
})

const flush = () => vi.runAllTimersAsync()

describe('historique d\'exobiologie depuis le journal', () => {
  it('envoie chaque prélèvement avec son commandant, sa variante et son montant attendu', async () => {
    play([commander, organic('Log', '2026-06-10T18:55:55Z'), organic('Analyse', '2026-06-10T19:05:00Z')])
    await flush()
    expect(recordSamples.mock.calls[0][0]).toEqual({ fid: 'F386967', name: 'huiitre' })
    const sent = recordSamples.mock.calls[0][1]
    expect(sent).toHaveLength(2)
    expect(sent[0]).toMatchObject({
      sampledAt: '2026-06-10T18:55:55Z', scanType: 'Log',
      genusSymbol: '$Codex_Ent_Stratum_Genus_Name;', speciesName: 'Stratum Tectonicas',
      variantSymbol: '$Codex_Ent_Stratum_07_M_Name;', variantName: 'Stratum Tectonicas - Vert',
      systemAddress: 7252723115753, systemName: null, bodyId: 10, bodyName: null, expectedValue: 19010800,
    })
  })

  it('envoie une ligne par espèce vendue, numérotée dans la vente', async () => {
    play([commander, sale])
    await flush()
    expect(recordSales.mock.calls[0][1].map((line: { lineIndex: number }) => line.lineIndex)).toEqual([0, 1])
    expect(recordSales.mock.calls[0][1][0]).toMatchObject({ marketId: 4268656643, value: 19010800, bonus: 0, stationName: null })
  })

  it('compte à la mort les analyses non vendues perdues', async () => {
    play([commander, organic('Analyse', '2026-06-10T19:05:00Z'), died])
    await flush()
    expect(recordDeaths.mock.calls[0][1]).toEqual([{ diedAt: '2026-06-12T10:00:00Z', lostCount: 1, lostExpectedValue: 19010800 }])
  })

  it('envoie les anciennes lignes sous le nom actuel du commandant', async () => {
    play([commander, organic('Log', '2026-06-10T18:55:55Z'), { ...commander, timestamp: '2026-07-01T00:00:00Z', Name: 'nouveau' }])
    await flush()
    expect(recordSamples.mock.calls[0][0]).toEqual({ fid: 'F386967', name: 'nouveau' })
  })

  it('n\'envoie rien sans commandant connu', async () => {
    play([organic('Log', '2026-06-10T18:55:55Z')])
    await flush()
    expect(recordSamples).not.toHaveBeenCalled()
  })

  it('découpe un gros historique en lots de 500', async () => {
    play([commander, ...Array.from({ length: 1001 }, (_, i) => organic('Log', new Date(Date.UTC(2026, 5, 10, 0, 0, i)).toISOString()))])
    await flush()
    expect(recordSamples.mock.calls.map(call => call[1].length)).toEqual([500, 500, 1])
  })
})

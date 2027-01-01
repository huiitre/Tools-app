import { gameText } from '@/modules/EliteDangerous/gameTexts/gameText'
import { subscribeJournal } from '@/modules/EliteDangerous/journal/journal.dispatcher'
import type { JournalEvent } from '@/modules/EliteDangerous/journal/journal.types'
import type { ScanOrganicEvent, SellOrganicDataEvent, StatusFile } from '@/modules/EliteDangerous/journal/journal.events'
import type { Commander, OrganicSampleScan } from '@/modules/EliteDangerous/exobiology/types/exobiology.types'
import { useSamplingStore } from '@/modules/EliteDangerous/exobiology/store/sampling.store'
import { useUnsoldSamplesStore } from '@/modules/EliteDangerous/exobiology/store/unsold.store'
import { useExobioHistoryStore } from '@/modules/EliteDangerous/exobiology/store/exobioHistory.store'
import { useNavigationStore } from '@/modules/EliteDangerous/navigation/store/navigation.store'
import { useCurrentSystemStore } from '@/modules/EliteDangerous/system/store/currentSystem.store'
import { useCommanderStore } from '@/modules/EliteDangerous/commander/store/commander.store'
import { findSpecies } from '@/modules/EliteDangerous/exobiology/utils/exobioKnowledge'
import { firstLoggedBonusLikely } from '@/modules/EliteDangerous/exobiology/utils/bioPredict'
import { unsoldTotal } from '@/modules/EliteDangerous/exobiology/utils/unsoldSamples'

// Traduit ScanOrganic, SellOrganicData, Died et Status.json en prélèvements, ventes, historique et position :
// seul fichier de ce domaine à connaître leur format.

// Status.json : position présente seulement près de la surface d'un astre.
export function connectSamplingToJournal(): void {
  const sampling = useSamplingStore()
  const unsold = useUnsoldSamplesStore()
  const current = useCurrentSystemStore()
  const navigation = useNavigationStore()
  const history = useExobioHistoryStore()
  const commanderStore = useCommanderStore()
  // Commandant de la session en cours, lu par son propre domaine : le jeu l'écrit avant tout prélèvement.
  const currentCommander = (): Commander | null => {
    const state = commanderStore.commander
    return state ? { fid: state.fid, name: state.name } : null
  }

  // Bonus ×5 attendu, comme pour la prédiction : astre jamais foulé d'un système inhabité. Le système courant a déjà
  // reçu ce ScanOrganic (adaptateur branché avant).
  const recordOrganic = (organic: ScanOrganicEvent) => {
    const system = current.system?.id64 === organic.SystemAddress ? current.system : null
    const body = system?.bodies.find(item => item.bodyId === organic.Body) ?? null
    const species = findSpecies(organic.Species) ?? findSpecies(gameText(organic.Species) ?? '')
    const speciesName = species?.name ?? gameText(organic.Species) ?? organic.Species
    const value = species?.value ?? 0
    const bonusExpected = firstLoggedBonusLikely(body?.details?.wasFootfalled ?? null, system?.populated ?? false, organic.WasLogged ?? null)
    if (organic.ScanType === 'Analyse') {
      unsold.addAnalysed({ speciesSymbol: organic.Species, species: speciesName, bodyName: body?.name ?? null, value, bonusExpected })
    }
    const commander = currentCommander()
    if (!commander) return
    history.addSample(commander, {
      sampledAt: organic.timestamp,
      scanType: organic.ScanType,
      genusSymbol: organic.Genus,
      speciesSymbol: organic.Species,
      speciesName,
      variantSymbol: organic.Variant,
      variantName: gameText(organic.Variant) ?? organic.Variant,
      systemAddress: organic.SystemAddress,
      systemName: system?.name ?? null,
      bodyId: organic.Body,
      bodyName: body?.name ?? null,
      expectedValue: value,
      bonusExpected,
    })
  }

  subscribeJournal({
    onReset: () => {
      sampling.reset()
      unsold.reset()
      history.reset()
    },
    handlers: {
      ScanOrganic: (event, live) => {
        const organic = event as ScanOrganicEvent
        sampling.recordScan({
          scanType: organic.ScanType,
          systemAddress: organic.SystemAddress,
          bodyId: organic.Body,
          speciesSymbol: organic.Species,
          speciesLabel: gameText(organic.Species) ?? organic.Species,
        }, live)
        recordOrganic(organic)
      },
      SellOrganicData: (event) => {
        const sale = event as SellOrganicDataEvent
        unsold.sell(sale.BioData.map(sold => ({
          speciesSymbol: sold.Species,
          speciesLabel: gameText(sold.Species) ?? sold.Species,
          bonus: sold.Bonus > 0,
        })))
        const commander = currentCommander()
        if (!commander) return
        const station = navigation.dockedStation?.marketId === sale.MarketID ? navigation.dockedStation.name : null
        history.addSales(commander, sale.BioData.map((sold, lineIndex) => ({
          soldAt: sale.timestamp,
          marketId: sale.MarketID,
          stationName: station,
          lineIndex,
          genusSymbol: sold.Genus,
          speciesSymbol: sold.Species,
          speciesName: findSpecies(sold.Species)?.name ?? gameText(sold.Species) ?? sold.Species,
          variantSymbol: sold.Variant,
          variantName: gameText(sold.Variant) ?? sold.Variant,
          value: sold.Value,
          bonus: sold.Bonus,
        })))
      },
      // Les analyses non vendues sont perdues : elles sont comptées avant d'être vidées.
      Died: (event) => {
        sampling.abandonSeries()
        const commander = currentCommander()
        if (commander) {
          history.addDeath(commander, {
            diedAt: event.timestamp,
            lostCount: unsold.samples.length,
            lostExpectedValue: unsoldTotal(unsold.samples),
          })
        }
        unsold.reset()
      },
    },
    stateFiles: {
      'Status.json': (file) => {
        const status = file as StatusFile
        const onSurface = status.Latitude !== undefined && status.Longitude !== undefined && status.BodyName && status.PlanetRadius
        sampling.setPosition(onSurface
          ? { bodyName: status.BodyName!, latitude: status.Latitude!, longitude: status.Longitude!, heading: status.Heading ?? 0, radiusM: status.PlanetRadius! }
          : null)
      },
    },
  })
}

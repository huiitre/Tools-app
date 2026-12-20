import { subscribeJournal } from '@/modules/EliteDangerous/journal/journal.dispatcher'
import type { JournalEvent } from '@/modules/EliteDangerous/journal/journal.types'
import type { Commander, OrganicSampleScan } from '@/modules/EliteDangerous/exobiology/types/exobiology.types'
import { useSamplingStore } from '@/modules/EliteDangerous/exobiology/store/sampling.store'
import { useUnsoldSamplesStore } from '@/modules/EliteDangerous/exobiology/store/unsold.store'
import { useExobioHistoryStore } from '@/modules/EliteDangerous/exobiology/store/exobioHistory.store'
import { useNavigationStore } from '@/modules/EliteDangerous/navigation/store/navigation.store'
import { useCurrentSystemStore } from '@/modules/EliteDangerous/system/store/currentSystem.store'
import { findSpecies } from '@/modules/EliteDangerous/exobiology/utils/exobioKnowledge'
import { firstLoggedBonusLikely } from '@/modules/EliteDangerous/exobiology/utils/bioPredict'
import { unsoldTotal } from '@/modules/EliteDangerous/exobiology/utils/unsoldSamples'

// Traduit ScanOrganic, SellOrganicData, Died, Commander et Status.json en prélèvements, ventes, historique et position :
// seul fichier de ce domaine à connaître leur format.

interface OrganicEvent extends JournalEvent {
  ScanType: OrganicSampleScan['scanType']
  Genus: string
  Species: string
  Species_Localised?: string
  Variant: string
  Variant_Localised?: string
  SystemAddress: number
  Body: number
  WasLogged?: boolean
}

interface SellEvent extends JournalEvent {
  MarketID: number
  BioData: {
    Genus: string
    Species: string
    Species_Localised?: string
    Variant: string
    Variant_Localised?: string
    Value: number
    Bonus: number
  }[]
}

interface CommanderEvent extends JournalEvent {
  FID: string
  Name: string
}

// Status.json : position présente seulement près de la surface d'un astre.
interface StatusFile extends JournalEvent {
  Latitude?: number
  Longitude?: number
  Heading?: number
  BodyName?: string
  PlanetRadius?: number
}

export function connectSamplingToJournal(): void {
  const sampling = useSamplingStore()
  const unsold = useUnsoldSamplesStore()
  const current = useCurrentSystemStore()
  const navigation = useNavigationStore()
  const history = useExobioHistoryStore()
  // Commandant de la session en cours : le jeu l'écrit au chargement de la partie, avant tout prélèvement.
  let commander: Commander | null = null

  // Bonus ×5 attendu, comme pour la prédiction : astre jamais foulé d'un système inhabité. Le système courant a déjà
  // reçu ce ScanOrganic (adaptateur branché avant).
  const recordOrganic = (organic: OrganicEvent) => {
    const system = current.system?.id64 === organic.SystemAddress ? current.system : null
    const body = system?.bodies.find(item => item.bodyId === organic.Body) ?? null
    const species = findSpecies(organic.Species) ?? findSpecies(organic.Species_Localised ?? '')
    const speciesName = species?.name ?? organic.Species_Localised ?? organic.Species
    const value = species?.value ?? 0
    const bonusExpected = firstLoggedBonusLikely(body?.details?.wasFootfalled ?? null, system?.populated ?? false, organic.WasLogged ?? null)
    if (organic.ScanType === 'Analyse') {
      unsold.addAnalysed({ speciesSymbol: organic.Species, species: speciesName, bodyName: body?.name ?? null, value, bonusExpected })
    }
    if (!commander) return
    history.addSample(commander.fid, {
      sampledAt: organic.timestamp,
      scanType: organic.ScanType,
      genusSymbol: organic.Genus,
      speciesSymbol: organic.Species,
      speciesName,
      variantSymbol: organic.Variant,
      variantName: organic.Variant_Localised ?? organic.Variant,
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
      commander = null
    },
    handlers: {
      ScanOrganic: (event, live) => {
        const organic = event as OrganicEvent
        sampling.recordScan({
          scanType: organic.ScanType,
          systemAddress: organic.SystemAddress,
          bodyId: organic.Body,
          speciesSymbol: organic.Species,
          speciesLabel: organic.Species_Localised ?? organic.Species,
        }, live)
        recordOrganic(organic)
      },
      SellOrganicData: (event) => {
        const sale = event as SellEvent
        unsold.sell(sale.BioData.map(sold => ({
          speciesSymbol: sold.Species,
          speciesLabel: sold.Species_Localised ?? sold.Species,
          bonus: sold.Bonus > 0,
        })))
        if (!commander) return
        const station = navigation.dockedStation?.marketId === sale.MarketID ? navigation.dockedStation.name : null
        history.addSales(commander.fid, sale.BioData.map((sold, lineIndex) => ({
          soldAt: sale.timestamp,
          marketId: sale.MarketID,
          stationName: station,
          lineIndex,
          genusSymbol: sold.Genus,
          speciesSymbol: sold.Species,
          speciesName: findSpecies(sold.Species)?.name ?? sold.Species_Localised ?? sold.Species,
          variantSymbol: sold.Variant,
          variantName: sold.Variant_Localised ?? sold.Variant,
          value: sold.Value,
          bonus: sold.Bonus,
        })))
      },
      // Les analyses non vendues sont perdues : elles sont comptées avant d'être vidées.
      Died: (event) => {
        sampling.abandonSeries()
        if (commander) {
          history.addDeath(commander.fid, {
            diedAt: event.timestamp,
            lostCount: unsold.samples.length,
            lostExpectedValue: unsoldTotal(unsold.samples),
          })
        }
        unsold.reset()
      },
      Commander: (event) => {
        const game = event as CommanderEvent
        commander = { fid: game.FID, name: game.Name }
        history.setCommander(commander)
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

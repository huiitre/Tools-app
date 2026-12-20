import { subscribeJournal } from '@/modules/EliteDangerous/journal/journal.dispatcher'
import type { JournalEvent } from '@/modules/EliteDangerous/journal/journal.types'
import type { OrganicSampleScan } from '@/modules/EliteDangerous/exobiology/types/exobiology.types'
import { useSamplingStore } from '@/modules/EliteDangerous/exobiology/store/sampling.store'
import { useUnsoldSamplesStore } from '@/modules/EliteDangerous/exobiology/store/unsold.store'
import { useCurrentSystemStore } from '@/modules/EliteDangerous/system/store/currentSystem.store'
import { findSpecies } from '@/modules/EliteDangerous/exobiology/utils/exobioKnowledge'
import { firstLoggedBonusLikely } from '@/modules/EliteDangerous/exobiology/utils/bioPredict'

// Traduit ScanOrganic, SellOrganicData, Died et Status.json en prélèvements, ventes et position : seul fichier de ce
// domaine à connaître leur format.

interface OrganicEvent extends JournalEvent {
  ScanType: OrganicSampleScan['scanType']
  Species: string
  Species_Localised?: string
  SystemAddress: number
  Body: number
  WasLogged?: boolean
}

interface SellEvent extends JournalEvent {
  BioData: { Species: string; Species_Localised?: string; Bonus: number }[]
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

  // Bonus ×5 attendu, comme pour la prédiction : astre jamais foulé d'un système inhabité. Le système courant a déjà
  // reçu ce ScanOrganic (adaptateur branché avant).
  const recordAnalysed = (organic: OrganicEvent) => {
    const system = current.system?.id64 === organic.SystemAddress ? current.system : null
    const body = system?.bodies.find(item => item.bodyId === organic.Body) ?? null
    const species = findSpecies(organic.Species) ?? findSpecies(organic.Species_Localised ?? '')
    unsold.addAnalysed({
      speciesSymbol: organic.Species,
      species: species?.name ?? organic.Species_Localised ?? organic.Species,
      bodyName: body?.name ?? null,
      value: species?.value ?? 0,
      bonusExpected: firstLoggedBonusLikely(body?.details?.wasFootfalled ?? null, system?.populated ?? false, organic.WasLogged ?? null),
    })
  }

  subscribeJournal({
    onReset: () => {
      sampling.reset()
      unsold.reset()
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
        if (organic.ScanType === 'Analyse') recordAnalysed(organic)
      },
      SellOrganicData: (event) => {
        unsold.sell((event as SellEvent).BioData.map(sold => ({
          speciesSymbol: sold.Species,
          speciesLabel: sold.Species_Localised ?? sold.Species,
          bonus: sold.Bonus > 0,
        })))
      },
      Died: () => unsold.reset(),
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

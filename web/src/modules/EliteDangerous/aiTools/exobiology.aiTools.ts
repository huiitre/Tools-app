import type { AiTool } from '@/modules/Core/AiTools/aiTools.types'
import { useEliteJournalStore } from '@/modules/EliteDangerous/journal/journal.store'
import { useUnsoldSamplesStore } from '@/modules/EliteDangerous/exobiology/store/unsold.store'
import { payout } from '@/modules/EliteDangerous/exobiology/utils/bioPredict'
import { bodyFacts, systemExobiology } from '@/modules/EliteDangerous/exobiology/utils/bodyExobiology'
import { unsoldTotal } from '@/modules/EliteDangerous/exobiology/utils/unsoldSamples'
import { useBodyFilterStore } from '@/modules/EliteDangerous/system/store/bodyFilter.store'
import { useCurrentSystemStore } from '@/modules/EliteDangerous/system/store/currentSystem.store'

const NO_ARGUMENTS = { type: 'object', properties: {}, additionalProperties: false }

// Sans journal lu, une liste vide voudrait dire « rien » alors que Tools ne sait pas.
function requireJournal() {
  if (useEliteJournalStore().status.state !== 'reading') throw new Error("Le journal du jeu n'est pas lu : vérifie son dossier dans Tools, réglages d'Elite Dangerous.")
}

export const EXOBIOLOGY_AI_TOOLS: AiTool[] = [
  {
    name: 'elite_unsold_samples',
    title: 'Prélèvements non vendus',
    description: "Espèces analysées et pas encore vendues chez Vista Genomics, avec leur valeur. Perdues en cas de mort.",
    readOnly: true,
    inputSchema: NO_ARGUMENTS,
    run: async () => {
      requireJournal()
      const samples = useUnsoldSamplesStore().samples
      return {
        count: samples.length,
        total: unsoldTotal(samples),
        // bonusExpected : ×5 de première découverte compris dans value, probable mais pas garanti.
        samples: samples.map(sample => ({
          species: sample.species, body: sample.bodyName, value: payout(sample.value, sample.bonusExpected), bonusExpected: sample.bonusExpected,
        })),
      }
    },
  },
  {
    name: 'elite_current_system_biology',
    title: 'Espèces du système actuel',
    description: 'Espèces biologiques trouvées ou possibles sur chaque planète du système où se trouve le commandant, avec probabilité et valeur.',
    readOnly: true,
    inputSchema: NO_ARGUMENTS,
    run: async () => {
      requireJournal()
      const system = useCurrentSystemStore().system
      if (!system) throw new Error('Système actuel inconnu : lance le jeu une fois avec Tools ouvert.')
      const excludedSpecies = useBodyFilterStore().excludedSpecies
      const exobiology = systemExobiology(system, excludedSpecies)
      return {
        system: system.name,
        bodiesKnown: system.bodies.length,
        bodyCount: system.bodyCount,
        // Nombre d'espèces décochées par l'utilisateur dans Tools, donc absentes de species.
        hiddenSpecies: excludedSpecies.length,
        planets: system.bodies.filter(body => exobiology[body.bodyId]).map(body => {
          const facts = bodyFacts(system, body)
          return {
            name: body.name,
            type: body.type,
            distanceLs: body.distanceLs,
            landable: body.landable,
            gravityG: facts?.gravityG,
            temperatureK: facts?.temperatureK,
            alreadyFootfalled: body.details?.wasFootfalled ?? null,
            biologicalSignals: body.biologicalSignals,
            // state : probable, confirmed (genre vu au scan de surface), sampled, analysed.
            species: exobiology[body.bodyId].lines.map(line => ({
              species: line.species, state: line.state, probability: Math.round(line.likelihood * 100) / 100,
              value: line.payout, bonusIncluded: line.bonus, samples: line.samples, colour: line.colour,
            })),
          }
        }),
      }
    },
  },
]

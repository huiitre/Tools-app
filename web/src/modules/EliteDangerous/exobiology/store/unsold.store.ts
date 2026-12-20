import { defineStore } from 'pinia'
import { ref } from 'vue'
import type { SoldSample, UnsoldSample } from '@/modules/EliteDangerous/exobiology/types/exobiology.types'
import { sellSamples } from '@/modules/EliteDangerous/exobiology/utils/unsoldSamples'

// Analyses pas encore vendues, reconstituées depuis tout l'historique du journal.
// shortcut: une vente écrite sans le détail des espèces (gros lots) ne retire rien ; absente de l'historique au
// 20/12/2026, ajouter un bouton « vider la liste » si elle apparaît.
export const useUnsoldSamplesStore = defineStore('eliteUnsoldSamples', () => {
  const samples = ref<UnsoldSample[]>([])

  function addAnalysed(sample: UnsoldSample) {
    samples.value.push(sample)
  }

  function sell(sold: SoldSample[]) {
    samples.value = sellSamples(samples.value, sold)
  }

  // Mort : les données non vendues sont perdues.
  function reset() {
    samples.value = []
  }

  return { samples, addAnalysed, sell, reset }
})

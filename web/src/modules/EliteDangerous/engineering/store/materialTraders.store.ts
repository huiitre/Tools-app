import { defineStore } from 'pinia'
import { ref } from 'vue'
import * as engineeringFetch from '../fetch/engineering.fetch'
import type { NearestTrader } from '../types/engineering.types'

// Courtier le plus proche pour chaque famille qui a un échange à faire (l'API ne cherche que celles-là).
export const useMaterialTradersStore = defineStore('eliteMaterialTraders', () => {
  const traders = ref<NearestTrader[]>([])
  let latest = 0

  // Position inconnue : rien. Une réponse dépassée par un saut plus récent est ignorée.
  async function load(from: { x: number; y: number; z: number } | null) {
    const request = ++latest
    let found: NearestTrader[] = []
    try {
      if (from) found = (await engineeringFetch.fetchNearestTraders(from)).data
    } catch (e) {
      console.warn('[EliteEngineering] Courtiers les plus proches introuvables, redemandés au prochain saut', e)
    }
    if (request === latest) traders.value = found
  }

  return { traders, load }
})

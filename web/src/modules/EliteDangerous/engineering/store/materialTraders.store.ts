import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import * as engineeringFetch from '../fetch/engineering.fetch'
import type { NearestTrader } from '../types/engineering.types'

const traderKey = (trader: NearestTrader) => `${trader.family}|${trader.system}|${trader.station}`

// Courtier proposé pour chaque famille qui a un échange à faire (l'API ne cherche que celles-là) : le plus proche, sauf ceux passés.
export const useMaterialTradersStore = defineStore('eliteMaterialTraders', () => {
  // Plusieurs par famille, du plus proche au plus loin.
  const found = ref<NearestTrader[]>([])
  // Passés avec « suivant » : gardés d'un saut à l'autre, oubliés à la fermeture de Tools.
  const passed = ref<string[]>([])
  const traders = computed(() => {
    const families = [...new Set(found.value.map(trader => trader.family))]
    return families.map((family) => {
      const candidates = found.value.filter(trader => trader.family === family)
      return candidates.find(trader => !passed.value.includes(traderKey(trader))) ?? candidates[0]
    })
  })
  let latest = 0

  // Position inconnue : rien. Une réponse dépassée par un saut plus récent est ignorée.
  async function load(from: { x: number; y: number; z: number } | null) {
    const request = ++latest
    let answer: NearestTrader[] = []
    try {
      if (from) answer = (await engineeringFetch.fetchNearestTraders(from)).data
    } catch (e) {
      console.warn('[EliteEngineering] Courtiers les plus proches introuvables, redemandés au prochain saut', e)
    }
    if (request === latest) found.value = answer
  }

  // Après le dernier, retour au plus proche.
  function showNext(family: string) {
    const current = traders.value.find(trader => trader.family === family)
    if (!current) return
    passed.value.push(traderKey(current))
    const allPassed = found.value.filter(trader => trader.family === family).every(trader => passed.value.includes(traderKey(trader)))
    if (allPassed) passed.value = passed.value.filter(key => !key.startsWith(`${family}|`))
  }

  return { traders, load, showNext }
})

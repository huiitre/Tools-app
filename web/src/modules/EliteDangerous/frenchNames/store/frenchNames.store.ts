import { defineStore } from 'pinia'
import { ref } from 'vue'
import { useAuthStore } from '@/modules/Auth/auth.store'
import { RoleCode } from '@/modules/Auth/types/auth.types'
import { learnFrenchNames } from '../fetch/frenchNames.fetch'

const FLUSH_DELAY_MS = 1000
// Limite d'une requête, côté API.
const BATCH_SIZE = 2000

// Noms français vus en jeu : envoyés une fois à l'API, qui complète ceux qui manquent en base.
export const useFrenchNamesStore = defineStore('eliteFrenchNames', () => {
  // Augmente quand la base a gagné des noms : les pages affichées les relisent.
  const learned = ref(0)

  const pending = new Map<string, string>()
  const sent = new Set<string>()
  let timer: ReturnType<typeof setTimeout> | null = null

  function see(symbol: string, name: string) {
    if (sent.has(symbol) || pending.has(symbol)) return
    pending.set(symbol, name)
    timer ??= setTimeout(flush, FLUSH_DELAY_MS)
  }

  async function flush() {
    timer = null
    // Écrire demande le rôle User dans le module ; un compte en lecture seule n'envoie rien.
    if (!useAuthStore().hasModuleAccess('elite_dangerous', RoleCode.USER)) return
    const names = [...pending].map(([symbol, name]) => ({ symbol, name }))
    pending.clear()
    for (let start = 0; start < names.length; start += BATCH_SIZE) {
      const batch = names.slice(start, start + BATCH_SIZE)
      try {
        const { data } = await learnFrenchNames(batch)
        for (const entry of batch) sent.add(entry.symbol)
        learned.value += data.learned
      } catch (e) {
        // Rien n'est noté comme envoyé : un nom revu en jeu ou au prochain démarrage repart.
        console.warn('[EliteFrenchNames] Envoi impossible, refait plus tard', e)
      }
    }
  }

  return { learned, see }
})

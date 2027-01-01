import { defineStore } from 'pinia'
import { ref } from 'vue'
import { useAuthStore } from '@/modules/Auth/auth.store'
import { RoleCode } from '@/modules/Auth/types/auth.types'
import toast from '@/services/toast'
import { fetchGameTexts, learnGameTexts } from '../fetch/gameTexts.fetch'
import { setGameTexts } from '../gameText'

// Langue d'affichage de Tools ; seuls les textes d'un jeu dans cette langue sont envoyés.
const LANGUAGE = 'fr'
const FLUSH_DELAY_MS = 1000
// Limite d'une requête, côté API.
const BATCH_SIZE = 2000

// Textes du jeu : lus en base au lancement ; ceux vus en jeu sont envoyés une fois à l'API, qui complète la base.
export const useGameTextsStore = defineStore('eliteGameTexts', () => {
  // Augmente quand la base a gagné des textes : les pages affichées les relisent.
  const learned = ref(0)

  const pending = new Map<string, string>()
  const sent = new Set<string>()
  let timer: ReturnType<typeof setTimeout> | null = null

  async function load() {
    try {
      const { data } = await fetchGameTexts(LANGUAGE)
      setGameTexts(Object.fromEntries(data.map(entry => [entry.key, entry.text])))
    } catch {
      toast.error('Erreur lors du chargement des textes du jeu')
    }
  }

  function see(key: string, text: string) {
    if (sent.has(key) || pending.has(key)) return
    pending.set(key, text)
    timer ??= setTimeout(flush, FLUSH_DELAY_MS)
  }

  async function flush() {
    timer = null
    // Écrire demande le rôle User dans le module ; un compte en lecture seule n'envoie rien.
    if (!useAuthStore().hasModuleAccess('elite_dangerous', RoleCode.USER)) return
    const texts = [...pending].map(([key, text]) => ({ key, text }))
    pending.clear()
    for (let start = 0; start < texts.length; start += BATCH_SIZE) {
      const batch = texts.slice(start, start + BATCH_SIZE)
      try {
        const { data } = await learnGameTexts(LANGUAGE, batch)
        for (const entry of batch) sent.add(entry.key)
        learned.value += data.learned
      } catch (e) {
        // Rien n'est noté comme envoyé : un texte revu en jeu ou au prochain démarrage repart.
        console.warn('[EliteGameTexts] Envoi impossible, refait plus tard', e)
      }
    }
  }

  return { learned, load, see }
})

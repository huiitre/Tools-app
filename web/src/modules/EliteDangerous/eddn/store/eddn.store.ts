import { computed, ref } from 'vue'
import { defineStore } from 'pinia'
import { coreHubConnection } from '@/modules/Core/Realtime/infrastructure/coreHubConnection'
import { fetchEddnActivity } from '../fetch/eddn.fetch'
import type { EddnActivity, EddnState } from '../types/eddn.types'

const TOPIC = 'elite.eddn'
const ACTIVITY_EVENT = 'EliteDangerous.EddnActivity'
const STORAGE_KEY = 'elite:eddn-reception'
// Le serveur envoie le débit toutes les 5 secondes : au-delà, la connexion est perdue.
const SILENCE_MS = 20_000

// Réception en direct d'EDDN, active tant qu'une page Elite est ouverte. La couper n'arrête ni le WebSocket ni l'écoute du serveur.
export const useEddnStore = defineStore('elite-eddn', () => {
  const activity = ref<EddnActivity | null>(null)
  const receiving = ref(localStorage.getItem(STORAGE_KEY) !== 'false')
  const silent = ref(false)
  let started = false
  let silenceTimer: ReturnType<typeof setTimeout> | undefined

  const state = computed<EddnState>(() => {
    if (!receiving.value) return 'off'
    if (!activity.value?.listening) return 'stopped'
    return silent.value || activity.value.messagesPerMinute === 0 ? 'silent' : 'live'
  })

  function apply(value: EddnActivity) {
    activity.value = value
    silent.value = false
    clearTimeout(silenceTimer)
    silenceTimer = setTimeout(() => { silent.value = true }, SILENCE_MS)
  }

  function follow() {
    coreHubConnection.on<EddnActivity>(ACTIVITY_EVENT, apply)
    coreHubConnection.followTopic(TOPIC)
  }

  function unfollow() {
    coreHubConnection.unfollowTopic(TOPIC)
    coreHubConnection.off(ACTIVITY_EVENT)
    clearTimeout(silenceTimer)
  }

  async function start() {
    if (started) return
    started = true
    if (receiving.value) follow()
    try {
      const { data } = await fetchEddnActivity()
      // Réception coupée : seule la disponibilité compte, pour afficher l'indicateur et le réglage.
      if (receiving.value && started) apply(data)
      else activity.value = data
    } catch {
      // Le prochain envoi du serveur rattrape l'état.
    }
  }

  function stop() {
    if (started && receiving.value) unfollow()
    started = false
  }

  function toggleReceiving() {
    receiving.value = !receiving.value
    localStorage.setItem(STORAGE_KEY, String(receiving.value))
    if (!started) return
    if (receiving.value) follow()
    else unfollow()
  }

  return { activity, receiving, state, start, stop, toggleReceiving }
})

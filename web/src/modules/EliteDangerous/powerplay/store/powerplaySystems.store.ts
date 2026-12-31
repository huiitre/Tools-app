import { defineStore } from 'pinia'
import { ref } from 'vue'
import { coreHubConnection } from '@/modules/Core/Realtime/infrastructure/coreHubConnection'
import { useEddnStore } from '@/modules/EliteDangerous/eddn/store/eddn.store'
import type { PowerplaySystem } from '../types/powerplay.types'

const TOPIC = 'elite.powerplay'
const CHANGED_EVENT = 'EliteDangerous.PowerplayChanged'

// Systèmes Powerplay déjà chargés, partagés par toutes les pages : un relevé reçu en direct se voit partout.
export const usePowerplaySystemsStore = defineStore('elitePowerplaySystems', () => {
  const systems = ref(new Map<number, PowerplaySystem>())
  let following = false

  function put(received: PowerplaySystem[]) {
    for (const system of received) {
      const known = systems.value.get(system.systemAddress)
      if (!known || known.observedAt <= system.observedAt) systems.value.set(system.systemAddress, system)
    }
  }

  // Le serveur envoie tous les changements : seuls ceux des systèmes déjà chargés sont gardés.
  function applyChanges(changes: PowerplaySystem[]) {
    put(changes.filter(system => systems.value.has(system.systemAddress)))
  }

  // Sans effet si la réception d'EDDN est coupée sur ce poste.
  function follow() {
    if (following || !useEddnStore().receiving) return
    following = true
    coreHubConnection.on<PowerplaySystem[]>(CHANGED_EVENT, applyChanges)
    coreHubConnection.followTopic(TOPIC)
  }

  function unfollow() {
    if (!following) return
    following = false
    coreHubConnection.unfollowTopic(TOPIC)
    coreHubConnection.off(CHANGED_EVENT)
  }

  return { systems, put, follow, unfollow }
})

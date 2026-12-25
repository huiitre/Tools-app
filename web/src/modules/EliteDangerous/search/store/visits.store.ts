import { defineStore } from 'pinia'
import { ref } from 'vue'

export const bodyKey = (systemId: number, bodyId: number): string => `${systemId}:${bodyId}`

// Où le commandant est déjà passé, d'après tout l'historique du journal. Vide hors de l'application.
export const useVisitsStore = defineStore('eliteVisits', () => {
  // Hors réactivité : des milliers de lignes relues au démarrage. `version` signale chaque changement.
  let systems = new Set<number>()
  let scanned = new Set<string>()
  let sampled = new Set<string>()
  const version = ref(0)
  const changed = () => { version.value++ }

  return {
    recordArrival: (systemId: number) => { systems.add(systemId); changed() },
    recordScan: (systemId: number, bodyId: number) => { scanned.add(bodyKey(systemId, bodyId)); changed() },
    recordSample: (systemId: number, bodyId: number) => { sampled.add(bodyKey(systemId, bodyId)); changed() },
    hasVisited: (systemId: number): boolean => version.value >= 0 && systems.has(systemId),
    hasScanned: (systemId: number, bodyId: number): boolean => version.value >= 0 && scanned.has(bodyKey(systemId, bodyId)),
    hasSampled: (systemId: number, bodyId: number): boolean => version.value >= 0 && sampled.has(bodyKey(systemId, bodyId)),
    reset: () => { systems = new Set(); scanned = new Set(); sampled = new Set(); changed() },
  }
})

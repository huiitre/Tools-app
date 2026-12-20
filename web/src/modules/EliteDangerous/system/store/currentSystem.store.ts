import { defineStore } from 'pinia'
import { ref } from 'vue'
import type { BodySignals, CurrentSystem, OrganicSample, ScannedBody } from '@/modules/EliteDangerous/system/types/system.types'
import { emptySystem, recordOrganic, recordScan, recordSignals } from '@/modules/EliteDangerous/system/utils/currentSystem'

// Contenu du système courant (étoiles, planètes, signaux). Ne connaît ni la source de ces données, ni les pages qui les lisent.
export const useCurrentSystemStore = defineStore('eliteCurrentSystem', () => {
  const system = ref<CurrentSystem | null>(null)

  // Le jeu peut redonner le système où l'on est déjà (reconnexion) : ce qui est déjà appris reste.
  function enterSystem(id64: number, name: string, starPos: number[] | null, populated: boolean) {
    if (system.value?.id64 === id64) return
    system.value = emptySystem(id64, name, starPos, populated)
  }

  // Les événements d'un autre système (arrivés en retard) sont ignorés.
  function isCurrent(id64: number): boolean {
    return system.value?.id64 === id64
  }

  function addScan(id64: number, scan: ScannedBody) {
    if (system.value && isCurrent(id64)) system.value = recordScan(system.value, scan)
  }

  function addSignals(id64: number, signals: BodySignals) {
    if (system.value && isCurrent(id64)) system.value = recordSignals(system.value, signals)
  }

  function addOrganic(id64: number, sample: OrganicSample) {
    if (system.value && isCurrent(id64)) system.value = recordOrganic(system.value, sample)
  }

  function setBodyCount(id64: number, count: number) {
    if (system.value && isCurrent(id64)) system.value = { ...system.value, bodyCount: count }
  }

  function markAllBodiesFound(id64: number) {
    if (system.value && isCurrent(id64)) system.value = { ...system.value, allBodiesFound: true }
  }

  function reset() {
    system.value = null
  }

  return { system, enterSystem, addScan, addSignals, addOrganic, setBodyCount, markAllBodiesFound, reset }
})

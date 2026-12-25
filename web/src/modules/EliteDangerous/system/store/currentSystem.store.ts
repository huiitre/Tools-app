import { defineStore } from 'pinia'
import { ref } from 'vue'
import type { BodySignals, CurrentSystem, OrganicSample, ScannedBody } from '@/modules/EliteDangerous/system/types/system.types'
import { dropUnfinishedOrganics, emptySystem, recordOrganic, recordScan, recordSignals } from '@/modules/EliteDangerous/system/utils/currentSystem'
import { footfallCandidates, recordFootfall, recordKnownBodies } from '@/modules/EliteDangerous/system/utils/knownBodies'
import { fetchFootfall, fetchKnownBodies } from '@/modules/EliteDangerous/system/fetch/galaxy.fetch'
import { useAuthStore } from '@/modules/Auth/auth.store'
import { RoleCode } from '@/modules/Auth/types/auth.types'

// Contenu du système courant (étoiles, planètes, signaux). Ne connaît ni la source de ces données, ni les pages qui les lisent.
export const useCurrentSystemStore = defineStore('eliteCurrentSystem', () => {
  const system = ref<CurrentSystem | null>(null)

  // Le jeu peut redonner le système où l'on est déjà (reconnexion) : ce qui est déjà appris reste.
  function enterSystem(id64: number, name: string, starPos: number[] | null, populated: boolean, jumpStarClass: string | null) {
    if (system.value?.id64 === id64) return
    system.value = emptySystem(id64, name, starPos, populated, jumpStarClass)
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

  // Mort : les prélèvements entamés sont perdus.
  function dropUnfinishedSamples() {
    if (system.value) system.value = dropUnfinishedOrganics(system.value)
  }

  function setBodyCount(id64: number, count: number) {
    if (system.value && isCurrent(id64)) system.value = { ...system.value, bodyCount: count }
  }

  function markAllBodiesFound(id64: number) {
    if (system.value && isCurrent(id64)) system.value = { ...system.value, allBodiesFound: true }
  }

  // Astres déjà connus des bases de la galaxie (Spansh, EDSM), puis leur foulé (EDGalaxyData). Échec : rien n'est ajouté.
  async function loadKnownBodies(id64: number) {
    if (!useAuthStore().hasModuleAccess('elite_dangerous', RoleCode.READ_ONLY)) return
    try {
      const known = await fetchKnownBodies(id64)
      if (!known || !system.value || !isCurrent(id64)) return
      system.value = recordKnownBodies(system.value, known)
      const candidates = footfallCandidates(system.value)
      if (candidates.length === 0) return
      const footfalls = await fetchFootfall(id64, candidates)
      if (system.value && isCurrent(id64)) system.value = recordFootfall(system.value, footfalls)
    } catch {
      // Bases injoignables : la liste reste celle des scans du commandant.
    }
  }

  function reset() {
    system.value = null
  }

  return { system, enterSystem, loadKnownBodies, addScan, addSignals, addOrganic, dropUnfinishedSamples, setBodyCount, markAllBodiesFound, reset }
})

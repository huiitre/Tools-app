import { defineStore } from 'pinia'
import { computed, ref, watch } from 'vue'
import { useCommanderStore } from '@/modules/EliteDangerous/commander/store/commander.store'
import type { Mission } from '../types/missions.types'
import { useMissionsStore } from './missions.store'

// Missions que l'overlay montre, choisies sur la page ; gardé d'une session à l'autre.
const STORAGE_KEY = 'elite.hiddenMissions'

// Missions décochées, par commandant : une nouvelle mission est donc cochée d'office.
function load(): Record<string, number[]> {
  try {
    return JSON.parse(localStorage.getItem(STORAGE_KEY) ?? '{}') as Record<string, number[]>
  } catch {
    // Valeur illisible : tout est coché.
    return {}
  }
}

export const useMissionFilterStore = defineStore('eliteMissionFilter', () => {
  const commander = useCommanderStore()
  const missions = useMissionsStore()
  const hidden = ref(load())
  // Demandé par l'utilisateur ; retenu par l'overlay lui-même.
  const overlayShown = ref(false)

  const hiddenIds = computed(() => hidden.value[commander.commander?.fid ?? ''] ?? [])
  const overlayMissions = computed<Mission[]>(() => missions.missions.filter(mission => isShown(mission.id)))

  watch(hidden, () => localStorage.setItem(STORAGE_KEY, JSON.stringify(hidden.value)), { deep: true })

  function isShown(id: number): boolean {
    return !hiddenIds.value.includes(id)
  }

  function toggle(id: number) {
    const fid = commander.commander?.fid
    if (!fid) return
    hidden.value[fid] = isShown(id) ? [...hiddenIds.value, id] : hiddenIds.value.filter(item => item !== id)
  }

  // Oublie les missions terminées. Un commandant absent des journaux lus garde ses choix.
  function forgetEnded() {
    for (const [fid, active] of Object.entries(missions.byCommander)) {
      const remaining = (hidden.value[fid] ?? []).filter(id => active.some(mission => mission.id === id))
      if (remaining.length > 0) hidden.value[fid] = remaining
      else delete hidden.value[fid]
    }
  }

  return { overlayShown, overlayMissions, isShown, toggle, forgetEnded }
})

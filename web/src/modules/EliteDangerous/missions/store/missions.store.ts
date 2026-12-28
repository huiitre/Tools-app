import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import { useCommanderStore } from '@/modules/EliteDangerous/commander/store/commander.store'
import type { Mission, MissionCheck, MissionDestination } from '../types/missions.types'
import { acceptMission, checkMissions, endMission, recordKill, redirectMission } from '../utils/missionLog'

// Missions en cours de chaque commandant lu dans le journal. Ne connaît ni la source de ces données, ni les pages qui les lisent.
export const useMissionsStore = defineStore('eliteMissions', () => {
  const commander = useCommanderStore()

  // Par FID : l'historique relu peut mêler plusieurs commandants.
  const byCommander = ref<Record<string, Mission[]>>({})
  const missions = computed(() => byCommander.value[commander.commander?.fid ?? ''] ?? [])

  // Le jeu écrit toujours le commandant avant ses missions.
  function change(rule: (missions: Mission[]) => Mission[]) {
    const fid = commander.commander?.fid
    if (fid) byCommander.value[fid] = rule(missions.value)
  }

  const accept = (mission: Mission) => change(list => acceptMission(list, mission))
  const redirect = (id: number, destination: MissionDestination | null) => change(list => redirectMission(list, id, destination))
  const end = (id: number) => change(list => endMission(list, id))
  const check = (state: MissionCheck) => change(list => checkMissions(list, state))
  const kill = (victimFaction: string) => change(list => recordKill(list, victimFaction))

  function reset() {
    byCommander.value = {}
  }

  return { byCommander, missions, accept, redirect, end, check, kill, reset }
})

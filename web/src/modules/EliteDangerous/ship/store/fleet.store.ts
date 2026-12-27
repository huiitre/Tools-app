import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import { useCommanderStore } from '@/modules/EliteDangerous/commander/store/commander.store'
import type { CommanderFleet, FleetShip } from '../types/ship.types'

// Vaisseaux possédés et leurs modules, tels que l'API les nomme.
export const useFleetStore = defineStore('eliteFleet', () => {
  const commanderStore = useCommanderStore()
  const fleets = ref<CommanderFleet[]>([])

  // null : commandant pas encore connu de l'API.
  const fleet = computed(() => fleets.value.find(candidate => candidate.commanderFid === commanderStore.shownFid) ?? null)
  const ships = computed<FleetShip[]>(() => fleet.value?.ships ?? [])

  function setFleets(loaded: CommanderFleet[]) {
    fleets.value = loaded
  }

  function clear() {
    fleets.value = []
  }

  return { fleet, ships, setFleets, clear }
})

import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import * as fleetCarrierFetch from '../fetch/fleetCarrier.fetch'
import type { FleetCarrier, PlannedCarrierRoute } from '../types/fleetCarrier.types'

// Limite de l'API, arrivée comprise.
const MAX_DESTINATIONS = 10

interface PlannedStop {
  key: number
  name: string | null
}

// Calcul d'une route de carrier : saisie et résultat gardés quand on change de page.
export const useCarrierPlannerStore = defineStore('eliteCarrierPlanner', () => {
  // null : position du carrier.
  const origin = ref<string | null>(null)
  // Systèmes de passage, dans l'ordre du voyage.
  const stops = ref<PlannedStop[]>([])
  const arrival = ref<string | null>(null)
  const planning = ref(false)
  const planned = ref<PlannedCarrierRoute | null>(null)
  let nextKey = 0

  const canAddStop = computed(() => stops.value.length < MAX_DESTINATIONS - 1)

  function addStop() {
    if (canAddStop.value) stops.value.push({ key: nextKey++, name: null })
  }

  function removeStop(key: number) {
    stops.value = stops.value.filter(stop => stop.key !== key)
  }

  async function plan(carrier: FleetCarrier) {
    planning.value = true
    planned.value = null
    try {
      const destinations = [...stops.value.map(stop => stop.name), arrival.value].map(name => name?.trim() ?? '').filter(name => name !== '')
      planned.value = (await fleetCarrierFetch.planCarrierRoute(carrier.id, origin.value?.trim() || null, destinations)).data
    } finally {
      planning.value = false
    }
  }

  function clearResult() {
    planned.value = null
  }

  return { origin, stops, arrival, planning, planned, canAddStop, addStop, removeStop, plan, clearResult }
})

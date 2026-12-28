import { defineStore } from 'pinia'
import { computed, ref, watch } from 'vue'
import { useCommanderStore } from '@/modules/EliteDangerous/commander/store/commander.store'
import { useNavigationStore } from '@/modules/EliteDangerous/navigation/store/navigation.store'
import { useShipStore } from '@/modules/EliteDangerous/ship/store/ship.store'
import * as searchFetch from '../fetch/search.fetch'
import type { CreatedItinerary, TravelSummary } from '../types/search.types'
import { DisplayableError } from '@/services/DisplayableError'

const NEUTRONS_STORAGE_KEY = 'elite_travel_neutrons'
const REFUEL_STORAGE_KEY = 'elite_travel_refuel'
const CHECK_EVERY_MS = 2000
// Spansh cherche une minute au plus, après une éventuelle file d'attente ; il ne dit pas quand aucune route n'existe.
const LONGEST_WAIT_MS = 180_000

const pause = (ms: number) => new Promise<void>(resolve => { setTimeout(resolve, ms) })

// Calcul d'un trajet avec le vaisseau piloté : saisie et résultat gardés quand on change de page.
export const useTravelPlannerStore = defineStore('eliteTravelPlanner', () => {
  const navigation = useNavigationStore()
  const ship = useShipStore()

  // Vide : position du commandant.
  const origin = ref<string | null>(null)
  const arrival = ref<string | null>(null)
  // Cochés par défaut.
  const useNeutrons = ref(localStorage.getItem(NEUTRONS_STORAGE_KEY) !== 'false')
  const refuelEverywhere = ref(localStorage.getItem(REFUEL_STORAGE_KEY) !== 'false')
  const planning = ref(false)
  const planned = ref<TravelSummary | null>(null)
  let plannedJob: string | null = null

  const source = computed(() => origin.value?.trim() || navigation.currentSystem?.name || null)

  watch(useNeutrons, value => localStorage.setItem(NEUTRONS_STORAGE_KEY, String(value)))
  watch(refuelEverywhere, value => localStorage.setItem(REFUEL_STORAGE_KEY, String(value)))

  async function plan(): Promise<TravelSummary> {
    const commander = useCommanderStore().commander
    if (!commander || !ship.info) throw new DisplayableError('Vaisseau inconnu : lance Tools (application de bureau) avec le journal du jeu.')
    if (!source.value) throw new DisplayableError('Position inconnue : indique le système de départ.')
    if (!arrival.value?.trim()) throw new DisplayableError("Indique le système d'arrivée.")
    planning.value = true
    clearResult()
    try {
      const { data: { jobId } } = await searchFetch.startTravelPlan({
        commanderFid: commander.fid,
        shipId: ship.info.id,
        source: source.value,
        destination: arrival.value.trim(),
        useNeutrons: useNeutrons.value,
        refuelEverywhere: refuelEverywhere.value,
        cargo: ship.cargoTonnes,
      })
      planned.value = await waitForResult(jobId)
      plannedJob = jobId
      return planned.value
    } finally {
      planning.value = false
    }
  }

  async function waitForResult(jobId: string): Promise<TravelSummary> {
    const deadline = Date.now() + LONGEST_WAIT_MS
    while (Date.now() < deadline) {
      await pause(CHECK_EVERY_MS)
      const { data } = await searchFetch.fetchTravelPlan(jobId)
      if (data.travel) return data.travel
    }
    throw new DisplayableError("Spansh n'a pas trouvé de route en 3 minutes : trajet sans doute impossible avec ce vaisseau.")
  }

  async function createItinerary(): Promise<CreatedItinerary> {
    if (!plannedJob) throw new DisplayableError("Calcule d'abord le trajet.")
    const { data } = await searchFetch.createTravelItinerary(plannedJob)
    clearResult()
    return data
  }

  function clearResult() {
    planned.value = null
    plannedJob = null
  }

  return { origin, arrival, useNeutrons, refuelEverywhere, planning, planned, source, plan, createItinerary }
})

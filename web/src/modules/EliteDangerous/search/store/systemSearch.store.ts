import { defineStore } from 'pinia'
import { computed, ref, shallowRef, watch } from 'vue'
import * as searchFetch from '../fetch/search.fetch'
import type { CreatedItinerary, MatchingSystem, SystemSearchCriteria, SystemSearchResult } from '../types/search.types'
import { cleanSystemCriteria, emptySystemCriteria, readStoredSystemCriteria, sameSystemFilters, storeSystemCriteria } from '../utils/systemSearchCriteria'
import { useSavedSearches } from './savedSearches'
import { useSearchOrigin } from './searchOrigin'

// Page « Systèmes » : critères, résultats et choix, gardés quand on change de page.
export const useSystemSearchStore = defineStore('eliteSystemSearch', () => {
  const stored = readStoredSystemCriteria()
  const criteria = ref<SystemSearchCriteria>(stored ?? emptySystemCriteria())
  const searching = ref(false)
  const result = shallowRef<SystemSearchResult | null>(null)
  // Départ et arrivée des résultats affichés : le formulaire peut avoir changé depuis.
  const searchedFrom = ref('')
  const searchedTo = ref<string | null>(null)
  // id64 des systèmes cochés.
  const chosen = ref(new Set<number>())

  watch(criteria, storeSystemCriteria, { deep: true })

  const { origin, prefillOrigin, originToSave, knownPosition } = useSearchOrigin(criteria, stored?.origin ?? null)
  const saved = useSavedSearches('SYSTEMS', {
    isUntouched: () => !stored && !result.value,
    matches: other => sameSystemFilters(other as SystemSearchCriteria, criteria.value),
    // Une recherche sans départ ni arrivée garde ceux du formulaire.
    apply: other => {
      const wanted = cleanSystemCriteria(other as SystemSearchCriteria)
      criteria.value = { ...wanted, origin: wanted.origin ?? criteria.value.origin, destination: wanted.destination ?? criteria.value.destination }
    },
    toSave: () => {
      const wanted = cleanSystemCriteria(criteria.value)
      return { ...wanted, origin: originToSave(wanted.origin) }
    },
  })

  const chosenSystems = computed<MatchingSystem[]>(() => (result.value?.systems ?? []).filter(system => chosen.value.has(system.id64)))

  function clearCriteria() {
    criteria.value = emptySystemCriteria()
    saved.closeSearch()
    prefillOrigin()
  }

  // Rien n'est coché d'avance : on va voir un système ou un autre, rarement tous.
  async function run() {
    const from = origin.value
    const wanted = { ...cleanSystemCriteria(criteria.value), origin: from }
    searching.value = true
    try {
      const { data } = await searchFetch.searchSystems(wanted, knownPosition(from))
      result.value = data
      searchedFrom.value = from
      searchedTo.value = wanted.destination
      chosen.value = new Set()
    } finally {
      searching.value = false
    }
  }

  function chooseAll(wanted: (system: MatchingSystem) => boolean) {
    chosen.value = new Set((result.value?.systems ?? []).filter(wanted).map(system => system.id64))
  }

  function chooseSystem(system: MatchingSystem, choose: boolean) {
    if (choose) chosen.value.add(system.id64)
    else chosen.value.delete(system.id64)
  }

  async function createItinerary(name: string, range: number): Promise<CreatedItinerary> {
    const { data } = await searchFetch.createBodyItinerary({
      name,
      source: searchedFrom.value,
      destination: searchedTo.value,
      range,
      systems: chosenSystems.value.map(system => ({ id64: system.id64, name: system.name, distance: system.distance, bodies: [] })),
    })
    return data
  }

  return {
    ...saved, criteria, origin, searching, result, searchedFrom, chosen, chosenSystems,
    prefillOrigin, clearCriteria, run, chooseAll, chooseSystem, createItinerary,
  }
})

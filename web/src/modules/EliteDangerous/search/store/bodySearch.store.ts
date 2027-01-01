import { defineStore } from 'pinia'
import { computed, ref, shallowRef, watch } from 'vue'
import { fetchFootfall } from '@/modules/EliteDangerous/system/fetch/galaxy.fetch'
import * as searchFetch from '../fetch/search.fetch'
import type { BodySearchCriteria, BodySearchResult, CreatedItinerary, FoundSystem } from '../types/search.types'
import { cleanCriteria, emptyCriteria, readStoredCriteria, sameFilters, storeCriteria } from '../utils/bodySearchCriteria'
import { useSavedSearches } from './savedSearches'
import { useSearchOrigin } from './searchOrigin'
import { bodyKey, useVisitsStore } from './visits.store'

// Limite de l'API par appel.
const FOOTFALL_BATCH = 6

export interface FootfallProgress {
  done: number
  total: number
}

// Page « Corps célestes » : critères, résultats et choix, gardés quand on change de page.
export const useBodySearchStore = defineStore('eliteBodySearch', () => {
  const visits = useVisitsStore()

  const stored = readStoredCriteria()
  const criteria = ref<BodySearchCriteria>(stored ?? emptyCriteria())
  const searching = ref(false)
  const result = shallowRef<BodySearchResult | null>(null)
  // Départ et arrivée des résultats affichés : le formulaire peut avoir changé depuis.
  const searchedFrom = ref('')
  const searchedTo = ref<string | null>(null)
  const chosen = ref(new Set<string>())
  // Foulée ou non, null si personne ne le sait ; absente tant qu'elle n'est pas vérifiée.
  const footfalls = ref(new Map<string, boolean | null>())
  const footfallProgress = ref<FootfallProgress | null>(null)
  let footfallRun = 0
  watch(criteria, storeCriteria, { deep: true })

  const { origin, prefillOrigin, originToSave, knownPosition } = useSearchOrigin(criteria, stored?.origin ?? null)
  const saved = useSavedSearches('BODIES', {
    isUntouched: () => !stored && !result.value,
    matches: other => sameFilters(other as BodySearchCriteria, criteria.value),
    // Une recherche sans départ ni arrivée garde ceux du formulaire.
    apply: other => {
      const wanted = cleanCriteria(other as BodySearchCriteria)
      criteria.value = { ...wanted, origin: wanted.origin ?? criteria.value.origin, destination: wanted.destination ?? criteria.value.destination }
    },
    toSave: () => {
      const wanted = cleanCriteria(criteria.value)
      return { ...wanted, origin: originToSave(wanted.origin) }
    },
  })

  const chosenSystems = computed<FoundSystem[]>(() => (result.value?.systems ?? [])
    .map(system => ({ ...system, bodies: system.bodies.filter(body => chosen.value.has(bodyKey(system.id64, body.bodyId))) }))
    .filter(system => system.bodies.length > 0))

  function clearCriteria() {
    criteria.value = emptyCriteria()
    saved.closeSearch()
    prefillOrigin()
  }

  // Les systèmes déjà visités sont décochés d'avance, et restent au choix.
  async function run() {
    const from = origin.value
    const wanted = { ...cleanCriteria(criteria.value), origin: from }
    const position = knownPosition(from)
    searching.value = true
    stopFootfalls()
    try {
      const { data } = await searchFetch.searchBodies(wanted, position)
      result.value = data
      searchedFrom.value = from
      searchedTo.value = wanted.destination
      footfalls.value = new Map()
      chooseAll(system => !visits.hasVisited(system.id64))
    } finally {
      searching.value = false
    }
  }

  function chooseAll(wanted: (system: FoundSystem) => boolean) {
    const systems = (result.value?.systems ?? []).filter(wanted)
    chosen.value = new Set(systems.flatMap(system => system.bodies.map(body => bodyKey(system.id64, body.bodyId))))
  }

  function chooseBody(systemId: number, bodyId: number, choose: boolean) {
    if (choose) chosen.value.add(bodyKey(systemId, bodyId))
    else chosen.value.delete(bodyKey(systemId, bodyId))
  }

  function chooseSystem(system: FoundSystem, choose: boolean) {
    for (const body of system.bodies) chooseBody(system.id64, body.bodyId, choose)
  }

  // Bonus ×5 : planètes choisies pas encore vérifiées, un appel à la fois. Celles déjà foulées sont décochées.
  // Rend le nombre de planètes décochées, ou null si la vérification a été arrêtée ou coupée par une panne.
  async function checkFootfalls(): Promise<number | null> {
    const run = ++footfallRun
    const systems = chosenSystems.value
      .map(system => ({ id64: system.id64, bodyIds: system.bodies.map(body => body.bodyId).filter(id => !footfalls.value.has(bodyKey(system.id64, id))) }))
      .filter(system => system.bodyIds.length > 0)
    const progress: FootfallProgress = { done: 0, total: systems.reduce((sum, system) => sum + system.bodyIds.length, 0) }
    footfallProgress.value = { ...progress }
    let removed = 0
    try {
      for (const system of systems) {
        for (let start = 0; start < system.bodyIds.length; start += FOOTFALL_BATCH) {
          const batch = system.bodyIds.slice(start, start + FOOTFALL_BATCH)
          const bodies = await fetchFootfall(system.id64, batch)
          if (run !== footfallRun) return null
          for (const body of bodies) {
            footfalls.value.set(bodyKey(system.id64, body.bodyId), body.wasFootfalled)
            if (!body.wasFootfalled) continue
            chooseBody(system.id64, body.bodyId, false)
            removed++
          }
          // Réponse incomplète : la source ne répond plus, inutile d'insister.
          if (bodies.length < batch.length) return null
          progress.done += batch.length
          footfallProgress.value = { ...progress }
        }
      }
      return removed
    } finally {
      if (run === footfallRun) footfallProgress.value = null
    }
  }

  function stopFootfalls() {
    footfallRun++
    footfallProgress.value = null
  }

  async function createItinerary(name: string, range: number): Promise<CreatedItinerary> {
    const { data } = await searchFetch.createBodyItinerary({
      name,
      source: searchedFrom.value,
      destination: searchedTo.value,
      range,
      systems: chosenSystems.value,
    })
    return data
  }

  return {
    ...saved, criteria, origin, searching, result, searchedFrom, chosen, chosenSystems, footfalls, footfallProgress,
    prefillOrigin, clearCriteria, run, chooseAll, chooseBody, chooseSystem,
    checkFootfalls, stopFootfalls, createItinerary,
  }
})

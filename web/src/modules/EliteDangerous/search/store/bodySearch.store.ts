import { defineStore } from 'pinia'
import { computed, ref, shallowRef, watch } from 'vue'
import { useNavigationStore } from '@/modules/EliteDangerous/navigation/store/navigation.store'
import { fetchFootfall } from '@/modules/EliteDangerous/system/fetch/galaxy.fetch'
import * as searchFetch from '../fetch/search.fetch'
import type { BodySearchCriteria, BodySearchResult, CreatedItinerary, FoundSystem, SavedSearch } from '../types/search.types'
import { cleanCriteria, emptyCriteria, readStoredCriteria, sameFilters, storeCriteria } from '../utils/bodySearchCriteria'
import { bodyKey, useVisitsStore } from './visits.store'

// Limite de l'API par appel.
const FOOTFALL_BATCH = 6

export interface FootfallProgress {
  done: number
  total: number
}

// Page « Corps célestes » : critères, résultats et choix, gardés quand on change de page.
export const useBodySearchStore = defineStore('eliteBodySearch', () => {
  const navigation = useNavigationStore()
  const visits = useVisitsStore()

  const searches = ref<SavedSearch[]>([])
  const activeSearchId = ref<number | null>(null)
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
  // Départ rempli par la page, et non tapé.
  let prefilledOrigin: string | null = null
  // Départ gardé de la dernière fois : la première position connue le remplace.
  let previousOrigin = stored?.origin ?? null

  watch(criteria, storeCriteria, { deep: true })

  const activeSearch = computed(() => searches.value.find(search => search.id === activeSearchId.value) ?? null)
  const activeSearchChanged = computed(() => activeSearch.value !== null && !sameFilters(activeSearch.value.criteria, criteria.value))
  const origin = computed(() => criteria.value.origin?.trim() || navigation.currentSystem?.name || '')
  const chosenSystems = computed<FoundSystem[]>(() => (result.value?.systems ?? [])
    .map(system => ({ ...system, bodies: system.bodies.filter(body => chosen.value.has(bodyKey(system.id64, body.bodyId))) }))
    .filter(system => system.bodies.length > 0))

  // À l'ouverture de la page seulement : un saut ne change pas le départ sous les yeux de l'utilisateur.
  // Position inconnue (navigateur, jeu jamais lancé) : le champ reste tel quel.
  function prefillOrigin() {
    const here = navigation.currentSystem?.name
    const typed = criteria.value.origin?.trim()
    if (!here || (typed && typed !== prefilledOrigin && typed !== previousOrigin)) return
    criteria.value.origin = here
    prefilledOrigin = here
    previousOrigin = null
  }

  // Critères à enregistrer : un départ rempli par la page n'en fait pas partie, il vaudra la position du moment.
  function criteriaToSave(): BodySearchCriteria {
    const saved = cleanCriteria(criteria.value)
    return saved.origin === prefilledOrigin ? { ...saved, origin: null } : saved
  }

  // Première visite : les critères de la première recherche système plutôt qu'un formulaire vide.
  async function loadSearches() {
    searches.value = (await searchFetch.fetchSearches()).data
    if (activeSearch.value) return
    if (!stored && !result.value && searches.value.length > 0) applySearch(searches.value[0])
    else activeSearchId.value = searches.value.find(search => sameFilters(search.criteria, criteria.value))?.id ?? null
  }

  // Une recherche sans départ ni arrivée garde ceux du formulaire.
  function applySearch(search: SavedSearch) {
    const saved = cleanCriteria(search.criteria)
    criteria.value = { ...saved, origin: saved.origin ?? criteria.value.origin, destination: saved.destination ?? criteria.value.destination }
    activeSearchId.value = search.id
  }

  function clearCriteria() {
    criteria.value = emptyCriteria()
    activeSearchId.value = null
    prefillOrigin()
  }

  async function saveAs(name: string, system: boolean) {
    const saved = criteriaToSave()
    const { data } = system ? await searchFetch.saveSystemSearch(name, saved) : await searchFetch.saveSearch(name, saved)
    await loadSearches()
    activeSearchId.value = data.id
  }

  async function updateActive() {
    const search = activeSearch.value
    if (!search) return
    const saved = criteriaToSave()
    if (search.code) await searchFetch.updateSystemSearch(search.id, search.name, saved)
    else await searchFetch.updateSearch(search.id, search.name, saved)
    await loadSearches()
  }

  async function removeActive() {
    const search = activeSearch.value
    if (!search) return
    if (search.code) await searchFetch.deleteSystemSearch(search.id)
    else await searchFetch.deleteSearch(search.id)
    searches.value = searches.value.filter(other => other.id !== search.id)
    activeSearchId.value = null
  }

  // Les systèmes déjà visités sont décochés d'avance, et restent au choix.
  async function run() {
    const from = origin.value
    const wanted = { ...cleanCriteria(criteria.value), origin: from }
    // Position lue dans le jeu : elle vaut aussi pour un système traversé que Spansh ne connaît pas encore.
    const known = navigation.arrivals.find(arrival => arrival.system.name.toLowerCase() === from.toLowerCase())?.system
    const position = known ? { x: known.x, y: known.y, z: known.z } : null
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
    searches, activeSearch, activeSearchChanged, criteria, origin, searching, result, searchedFrom, chosen, chosenSystems, footfalls, footfallProgress,
    prefillOrigin, loadSearches, applySearch, clearCriteria, saveAs, updateActive, removeActive, run, chooseAll, chooseBody, chooseSystem,
    checkFootfalls, stopFootfalls, createItinerary,
  }
})

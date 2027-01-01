import { computed, ref } from 'vue'
import * as searchFetch from '../fetch/search.fetch'
import type { SavedSearch, SearchCriteria, SearchType } from '../types/search.types'

// Formulaire auquel les recherches enregistrées s'appliquent.
export interface SearchForm {
  // Rien n'y a encore été rempli ni cherché.
  isUntouched: () => boolean
  matches: (saved: SearchCriteria) => boolean
  apply: (saved: SearchCriteria) => void
  toSave: () => SearchCriteria
}

// Recherches enregistrées d'un type : liste, celle qui est ouverte, et ses modifications.
export function useSavedSearches(type: SearchType, form: SearchForm) {
  const searches = ref<SavedSearch[]>([])
  const activeSearchId = ref<number | null>(null)
  const activeSearch = computed(() => searches.value.find(search => search.id === activeSearchId.value) ?? null)
  const activeSearchChanged = computed(() => activeSearch.value !== null && !form.matches(activeSearch.value.criteria))

  // Première visite : les critères de la première recherche système plutôt qu'un formulaire vide.
  async function loadSearches() {
    searches.value = (await searchFetch.fetchSearches(type)).data
    if (activeSearch.value) return
    if (form.isUntouched() && searches.value.length > 0) applySearch(searches.value[0])
    else activeSearchId.value = searches.value.find(search => form.matches(search.criteria))?.id ?? null
  }

  function applySearch(search: SavedSearch) {
    form.apply(search.criteria)
    activeSearchId.value = search.id
  }

  function closeSearch() {
    activeSearchId.value = null
  }

  async function saveAs(name: string, system: boolean) {
    const saved = form.toSave()
    const { data } = system ? await searchFetch.saveSystemSearch(type, name, saved) : await searchFetch.saveSearch(type, name, saved)
    await loadSearches()
    activeSearchId.value = data.id
  }

  async function updateActive() {
    const search = activeSearch.value
    if (!search) return
    const saved = form.toSave()
    if (search.code) await searchFetch.updateSystemSearch(search.id, type, search.name, saved)
    else await searchFetch.updateSearch(search.id, type, search.name, saved)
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

  return { searches, activeSearch, activeSearchChanged, loadSearches, applySearch, closeSearch, saveAs, updateActive, removeActive }
}

import { defineStore } from 'pinia'
import { ref, watch } from 'vue'
import type { BodyCategory, BodyFilter } from '@/modules/EliteDangerous/system/types/system.types'

// Filtre des astres choisi sur la page, appliqué aussi à l'overlay ; gardé d'une session à l'autre.
const STORAGE_KEY = 'elite.bodyFilter'

function load(): BodyFilter {
  try {
    const saved = JSON.parse(localStorage.getItem(STORAGE_KEY) ?? 'null') as BodyFilter | null
    if (saved && Array.isArray(saved.categories) && Array.isArray(saved.excludedSpecies)) return saved
  } catch {
    // Valeur illisible : filtre vide.
  }
  return { categories: [], excludedSpecies: [] }
}

export const useBodyFilterStore = defineStore('eliteBodyFilter', () => {
  const saved = load()
  const categories = ref<BodyCategory[]>(saved.categories)
  const excludedSpecies = ref<string[]>(saved.excludedSpecies)

  watch([categories, excludedSpecies], () => {
    const filter: BodyFilter = { categories: categories.value, excludedSpecies: excludedSpecies.value }
    localStorage.setItem(STORAGE_KEY, JSON.stringify(filter))
  }, { deep: true })

  function toggleCategory(category: BodyCategory) {
    categories.value = categories.value.includes(category)
      ? categories.value.filter(item => item !== category)
      : [...categories.value, category]
  }

  function setExcludedSpecies(species: string[]) {
    excludedSpecies.value = species
  }

  return { categories, excludedSpecies, toggleCategory, setExcludedSpecies }
})

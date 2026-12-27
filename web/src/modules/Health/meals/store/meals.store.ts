import { defineStore } from 'pinia'
import { createMeal, deleteMeal, fetchMeals, updateMeal } from '../fetch/meals.fetch'
import type { Meal, MealInput } from '../types/meals.types'

// Seul propriétaire des repas : suggestions et calendrier s'en déduisent, jamais gardés à part.
export const useMealsStore = defineStore('healthMeals', {
  state: () => ({
    // Du plus récent au plus ancien.
    meals: [] as Meal[],
    loaded: false,
    loading: false,
    error: null as string | null,
  }),

  actions: {
    async ensureLoaded() {
      if (this.loaded || this.loading) return
      await this.reload()
    },

    async reload() {
      this.loading = true
      this.error = null
      try {
        this.meals = await fetchMeals()
        this.loaded = true
      } catch {
        this.error = 'Impossible de charger tes repas.'
      } finally {
        this.loading = false
      }
    },

    // Un par un, dans l'ordre donné ; relus même si l'un d'eux est refusé.
    async create(inputs: MealInput[]) {
      try {
        for (const input of inputs) await createMeal(input)
      } finally {
        await this.reload()
      }
    },

    async update(mealId: number, input: MealInput) {
      await updateMeal(mealId, input)
      await this.reload()
    },

    async remove(mealId: number) {
      await deleteMeal(mealId)
      this.meals = this.meals.filter(meal => meal.id !== mealId)
    },
  },
})

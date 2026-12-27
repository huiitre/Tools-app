//* Repas de l'utilisateur, servis par l'API Core. Les écritures répondent sans corps.
import { clientCore } from '@/services/axiosInstance'
import type { Meal, MealInput } from '../types/meals.types'

// Du plus récent au plus ancien.
export async function fetchMeals(): Promise<Meal[]> {
  const { data } = await clientCore.get<Meal[]>('/meals')
  return data
}

export async function createMeal(input: MealInput): Promise<void> {
  await clientCore.post('/meals', input)
}

export async function updateMeal(mealId: number, input: MealInput): Promise<void> {
  await clientCore.patch(`/meals/${mealId}`, input)
}

export async function deleteMeal(mealId: number): Promise<void> {
  await clientCore.delete(`/meals/${mealId}`)
}

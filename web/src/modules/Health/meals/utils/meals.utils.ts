import { normalizeSearchText } from '@/utils/searchNormalize'
import { addDays } from '../../shared/utils/dates'
import type { Meal, MealMoment } from '../types/meals.types'

export const MOMENTS: MealMoment[] = ['MIDI', 'SOIR', 'AUTRE']
export const MOMENT_LABELS: Record<MealMoment, string> = { MIDI: 'Midi', SOIR: 'Soir', AUTRE: 'Autre' }

export const MAX_DESCRIPTION_LENGTH = 500

export interface MealSlot {
  eatenOn: string
  moment: MealMoment
}

// Repas déjà notés, les plus fréquents d'abord puis les plus récents ; la dernière façon de l'écrire est gardée.
export function mealSuggestions(meals: Meal[], text: string, limit: number): string[] {
  const query = normalizeSearchText(text.trim())
  const counts = new Map<string, { description: string; count: number }>()
  for (const meal of meals) {
    const key = normalizeSearchText(meal.description)
    const known = counts.get(key)
    if (known) known.count++
    else counts.set(key, { description: meal.description, count: 1 })
  }
  return [...counts.entries()]
    .filter(([key]) => key.includes(query) && key !== query)
    .sort((a, b) => b[1].count - a[1].count)
    .slice(0, limit)
    .map(([, suggestion]) => suggestion.description)
}

// Repas à noter ensuite, pour en enchaîner plusieurs : midi, puis soir, puis le lendemain midi sans dépasser aujourd'hui.
export function nextSlot(slot: MealSlot, today: string): MealSlot {
  if (slot.moment === 'MIDI') return { eatenOn: slot.eatenOn, moment: 'SOIR' }
  if (slot.moment === 'SOIR' && slot.eatenOn < today) return { eatenOn: addDays(slot.eatenOn, 1), moment: 'MIDI' }
  return slot
}

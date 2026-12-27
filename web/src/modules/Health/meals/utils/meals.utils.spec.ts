import { describe, expect, it } from 'vitest'
import type { Meal } from '../types/meals.types'
import { mealSuggestions, nextSlot } from './meals.utils'

const meal = (id: number, description: string): Meal => ({ id, eatenOn: '2026-12-27', moment: 'MIDI', description })

describe('repas', () => {
  const meals = [meal(5, 'Raclette'), meal(4, 'Pâtes au pesto'), meal(3, 'riz poulet'), meal(2, 'Riz poulet'), meal(1, 'pates au pesto')]

  it('propose les plus fréquents puis les plus récents, sans doublon d\'accent ou de casse', () => {
    expect(mealSuggestions(meals, '', 8)).toEqual(['Pâtes au pesto', 'riz poulet', 'Raclette'])
    expect(mealSuggestions(meals, '', 1)).toEqual(['Pâtes au pesto'])
  })

  it('filtre selon la saisie et ne propose pas ce qui est déjà écrit', () => {
    expect(mealSuggestions(meals, 'PAT', 8)).toEqual(['Pâtes au pesto'])
    expect(mealSuggestions(meals, 'raclette', 8)).toEqual([])
  })

  it('enchaîne les repas sans dépasser aujourd\'hui', () => {
    expect(nextSlot({ eatenOn: '2026-12-31', moment: 'MIDI' }, '2027-01-01')).toEqual({ eatenOn: '2026-12-31', moment: 'SOIR' })
    expect(nextSlot({ eatenOn: '2026-12-31', moment: 'SOIR' }, '2027-01-01')).toEqual({ eatenOn: '2027-01-01', moment: 'MIDI' })
    expect(nextSlot({ eatenOn: '2027-01-01', moment: 'SOIR' }, '2027-01-01')).toEqual({ eatenOn: '2027-01-01', moment: 'SOIR' })
  })
})

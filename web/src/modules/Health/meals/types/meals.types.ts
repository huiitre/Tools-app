export type MealMoment = 'MIDI' | 'SOIR' | 'AUTRE'

export interface MealInput {
  // Jour sans heure, « 2026-12-27 ».
  eatenOn: string
  moment: MealMoment
  description: string
}

export interface Meal extends MealInput {
  id: number
}

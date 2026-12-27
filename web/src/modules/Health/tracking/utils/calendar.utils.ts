import { addDays, dateOfKey, dayKey } from '../../shared/utils/dates'
import type { WeightLog } from '../../weightLogs/types/weightLogs.types'

export interface CalendarDay {
  key: string
  day: number
  inMonth: boolean
}

export interface WeekWeight {
  average: number
  // Écart avec la moyenne de la semaine précédente ; null si elle n'a aucune pesée.
  delta: number | null
}

// Semaines entières, du lundi au dimanche, qui couvrent le mois.
export function monthWeeks(year: number, month: number): CalendarDay[][] {
  const first = new Date(year, month, 1)
  const monday = addDays(dayKey(first), -((first.getDay() + 6) % 7))
  const last = dayKey(new Date(year, month + 1, 0))
  const weeks: CalendarDay[][] = []
  for (let start = monday; start <= last; start = addDays(start, 7)) {
    weeks.push(Array.from({ length: 7 }, (_, index) => {
      const key = addDays(start, index)
      const date = dateOfKey(key)
      return { key, day: date.getDate(), inMonth: date.getMonth() === month }
    }))
  }
  return weeks
}

function averageFrom(weightLogs: WeightLog[], monday: string): number | null {
  const end = addDays(monday, 7)
  const weights = weightLogs
    .filter(weightLog => {
      const key = dayKey(new Date(weightLog.logDate))
      return key >= monday && key < end
    })
    .map(weightLog => weightLog.weight)
  return weights.length ? weights.reduce((total, weight) => total + weight, 0) / weights.length : null
}

// Null si la semaine n'a aucune pesée.
export function weekWeight(weightLogs: WeightLog[], monday: string): WeekWeight | null {
  const average = averageFrom(weightLogs, monday)
  if (average === null) return null
  const previous = averageFrom(weightLogs, addDays(monday, -7))
  return { average, delta: previous === null ? null : average - previous }
}

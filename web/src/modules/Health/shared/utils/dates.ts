export const DAY = 24 * 60 * 60 * 1000

const pad = (value: number) => String(value).padStart(2, '0')

// Jour local, « 2026-12-27 ».
export function dayKey(date: Date): string {
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`
}

// Minuit local du jour : `new Date('2026-12-27')` serait lu en UTC.
export function dateOfKey(key: string): Date {
  const [year, month, day] = key.split('-').map(Number)
  return new Date(year, month - 1, day)
}

export function addDays(key: string, days: number): string {
  const date = dateOfKey(key)
  date.setDate(date.getDate() + days)
  return dayKey(date)
}

// Valeur d'un champ datetime-local, à l'heure locale.
export function toDateTimeInput(date: Date): string {
  return `${dayKey(date)}T${pad(date.getHours())}:${pad(date.getMinutes())}`
}

export function formatDay(key: string): string {
  return dateOfKey(key).toLocaleDateString('fr-FR', { weekday: 'short', day: 'numeric', month: 'short', year: '2-digit' })
}

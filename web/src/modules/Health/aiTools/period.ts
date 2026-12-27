import { dateOfKey, dayKey } from '../shared/utils/dates'

export const DATE = { type: 'string', pattern: '^\\d{4}-\\d{2}-\\d{2}$' }
export const DEFAULT_LIMIT = 30

// Arguments communs aux outils qui lisent une période.
export const PERIOD = {
  from: { ...DATE, description: 'Premier jour, comme 2026-12-01.' },
  to: { ...DATE, description: 'Dernier jour inclus.' },
  limit: { type: 'integer', minimum: 1, maximum: 400, description: `Nombre de résultats, ${DEFAULT_LIMIT} par défaut.` },
}

// Refuse un jour qui n'existe pas (« 2026-02-31 »).
export function requireDay(key: string): string {
  if (dayKey(dateOfKey(key)) !== key) throw new Error(`Date invalide : ${key}.`)
  return key
}

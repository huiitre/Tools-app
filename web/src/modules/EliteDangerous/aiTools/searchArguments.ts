import { findByName } from '@/modules/Core/AiTools/aiToolNames'
import type { ValueRange } from '@/modules/EliteDangerous/search/types/search.types'

// Arguments communs aux outils de recherche ; absents, ils gardent ceux de la recherche enregistrée.
export const RANGE = {
  type: 'object',
  properties: { min: { type: 'number' }, max: { type: 'number' } },
  additionalProperties: false,
}
export const NAMES = { type: 'array', items: { type: 'string' }, maxItems: 60 }

export interface PartialRange {
  min?: number
  max?: number
}

export function toRange(range: PartialRange | undefined, saved: ValueRange): ValueRange {
  return range ? { min: range.min ?? null, max: range.max ?? null } : saved
}

// Valeurs de Spansh, reconnues aussi par leur libellé français.
export function toChoices(wanted: string[] | undefined, saved: string[], choices: string[], label: (value: string) => string, what: string): string[] {
  return wanted ? wanted.map(name => findByName(choices, name, what, choice => [choice, label(choice)])) : saved
}

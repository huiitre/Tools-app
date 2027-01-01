import { normalizeSearchText } from '@/utils/searchNormalize'
import type { Blueprint, CraftRecipe, EngineerCard } from '../types/engineering.types'
import { ENGINEER_STEPS } from './engineerSteps'
import { blueprintLabel, craftTargetLabel, moduleTypeLabel } from './engineeringLabels'

// name : nom anglais des données, label : nom affiché. topGrade null : sans grade (modification à pied, effet expérimental).
export interface EngineerPlanGrade {
  name: string
  label: string
  topGrade: number | null
}

// target : nom anglais des données, label : nom affiché.
export interface EngineerWork {
  target: string
  label: string
  topGrade: number | null
  plans: EngineerPlanGrade[]
  experimentals: EngineerPlanGrade[]
}

// Ce qu'un ingénieur améliore, type par type, du plus haut grade au plus bas ; vide si les données ne le disent pas.
export function engineerWorks(engineer: string, blueprints: Blueprint[], crafts: CraftRecipe[]): EngineerWork[] {
  const works = new Map<string, EngineerWork>()
  const workOf = (target: string, label: string): EngineerWork => {
    const known = works.get(target)
    if (known) return known
    const created: EngineerWork = { target, label, topGrade: null, plans: [], experimentals: [] }
    works.set(target, created)
    return created
  }

  for (const blueprint of blueprints) {
    const offered = blueprint.grades.filter(grade => grade.engineers.includes(engineer))
    if (offered.length === 0) continue
    const work = workOf(blueprint.target, moduleTypeLabel(blueprint.target))
    if (blueprint.experimental) {
      work.experimentals.push({ name: blueprint.name, label: blueprintLabel(blueprint), topGrade: null })
      continue
    }
    const topGrade = Math.max(...offered.map(grade => grade.grade ?? 0))
    work.plans.push({ name: blueprint.name, label: blueprintLabel(blueprint), topGrade })
    work.topGrade = Math.max(work.topGrade ?? 0, topGrade)
  }

  for (const craft of crafts.filter(candidate => candidate.engineers.includes(engineer))) {
    workOf(craft.target, craftTargetLabel(craft.target)).plans.push({ name: craft.name, label: craft.name, topGrade: craft.grade })
  }

  return [...works.values()].sort((a, b) => (b.topGrade ?? 0) - (a.topGrade ?? 0) || a.label.localeCompare(b.label, 'fr'))
}

export interface EngineerEntry {
  card: EngineerCard
  works: EngineerWork[]
}

// Du débloqué au jamais croisé ; « Banni » en dernier.
const STEP_ORDER = [ENGINEER_STEPS.done, ENGINEER_STEPS.unlock, ENGINEER_STEPS.meet, ENGINEER_STEPS.discover, ENGINEER_STEPS.barred]

// Meilleur grade proposé pour ce qui est cherché ; null si rien ne correspond.
function searchedGrade(works: EngineerWork[], matches: (text: string) => boolean): number | null {
  const grades = works.flatMap((work) => {
    if (matches(work.label) || matches(work.target)) return [work.topGrade ?? 0]
    return [...work.plans, ...work.experimentals]
      .filter(plan => matches(plan.name) || matches(plan.label))
      .map(plan => plan.topGrade ?? 0)
  })
  return grades.length > 0 ? Math.max(...grades) : null
}

// Ingénieurs dont le nom, le lieu ou une amélioration contient la recherche : par état de déblocage, puis par grade, puis par nom.
export function searchEngineers(entries: EngineerEntry[], search: string): EngineerEntry[] {
  const query = normalizeSearchText(search.trim())
  const matches = (text: string) => normalizeSearchText(text).includes(query)
  return entries
    .map(entry => ({ entry, grade: query === '' ? 0 : searchedGrade(entry.works, matches) }))
    .filter(({ entry: { card }, grade }) => grade !== null || [card.name, card.system ?? '', card.base ?? ''].some(matches))
    .sort((a, b) => STEP_ORDER.indexOf(a.entry.card.step) - STEP_ORDER.indexOf(b.entry.card.step)
      || (b.grade ?? 0) - (a.grade ?? 0) || a.entry.card.name.localeCompare(b.entry.card.name, 'fr'))
    .map(({ entry }) => entry)
}

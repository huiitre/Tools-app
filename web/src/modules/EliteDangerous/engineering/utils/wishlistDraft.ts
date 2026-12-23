import type { Blueprint, BlueprintIngredient, FleetModule } from '../types/engineering.types'

// Essais proposés pour un plan : 1 par grade restant à faire. Même plan déjà posé au grade L : les grades inférieurs
// sont faits, le grade L seulement s'il n'est pas au maximum.
export function defaultRolls(blueprint: Blueprint, module: FleetModule | null): number[] {
  const available = new Set(blueprint.grades.map(entry => entry.grade))
  const current = module?.engineering && module.blueprint === blueprint.name ? module.engineering : null
  return [1, 2, 3, 4, 5].map(grade => {
    if (!available.has(grade)) return 0
    if (!current || grade > current.level) return 1
    return grade === current.level && current.quality < 1 ? 1 : 0
  })
}

// Matériaux de la ligne : ingrédients de chaque grade multipliés par ses essais, plus l'expérimental une fois.
export function draftIngredients(blueprint: Blueprint | null, rolls: number[], experimental: Blueprint | null): BlueprintIngredient[] {
  const totals = new Map<string, BlueprintIngredient>()
  const add = (ingredients: BlueprintIngredient[], times: number) => {
    for (const ingredient of ingredients) {
      const known = totals.get(ingredient.symbol)
      totals.set(ingredient.symbol, { ...ingredient, count: (known?.count ?? 0) + ingredient.count * times })
    }
  }
  for (const entry of blueprint?.grades ?? []) {
    if (entry.grade !== null && rolls[entry.grade - 1] > 0) add(entry.ingredients, rolls[entry.grade - 1])
  }
  for (const entry of experimental?.grades ?? []) add(entry.ingredients, 1)
  return [...totals.values()].sort((a, b) => (a.grade ?? 9) - (b.grade ?? 9) || a.name.localeCompare(b.name))
}

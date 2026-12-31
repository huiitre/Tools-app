import type { FleetModule, FleetShip } from '@/modules/EliteDangerous/ship/types/ship.types'
import type { Blueprint, BlueprintIngredient, WishlistLine } from '../types/engineering.types'

// Grades voulus d'un plan, avec les essais du rang le plus haut (1 au grade 1, 5 au grade 5) ; l'API les ajuste au rang réel.
// Chaque grade restant à faire jusqu'à maxGrade. Même plan déjà posé au grade L : les grades inférieurs
// sont faits, le grade L seulement s'il n'est pas au maximum.
export function defaultRolls(blueprint: Blueprint, module: FleetModule | null, maxGrade = 5): number[] {
  const available = new Set(blueprint.grades.map(entry => entry.grade))
  const current = module?.engineering && module.blueprint === blueprint.name ? module.engineering : null
  return [1, 2, 3, 4, 5].map(grade => {
    if (!available.has(grade) || grade > maxGrade) return 0
    if (!current || grade > current.level) return grade
    return grade === current.level && current.quality < 1 ? grade : 0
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

// Module visé par une ligne ; s'il a été changé ou vendu, un module sans amélioration tient sa place dans la fenêtre.
export function moduleOfLine(line: WishlistLine, ships: FleetShip[]): FleetModule {
  const ship = ships.find(candidate => candidate.shipId === line.shipId)
  const fitted = ship?.modules?.find(module => module.slot === line.slot && module.target === line.target)
  return fitted ?? {
    slot: line.slot ?? '', item: line.module ?? line.target, name: line.target, nameFr: null, category: null, class: null, rating: null,
    mount: null, target: line.target, engineering: null, blueprint: null, experimental: null,
  }
}

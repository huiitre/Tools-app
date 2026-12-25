import type { WorkshopItem } from '@/modules/Dofus/workshop/types/workshop.types'
import { baseIngredients } from './workshopCost'

export type ObtainedChange = { id: number; quantity: number }

export type ObtainedSpread = {
  required: number
  obtained: number
  changes: ObtainedChange[]
}

//* Répartit la quantité possédée d'une ressource entre les objets de l'atelier qui l'utilisent, dans l'ordre.
//* Un ingrédient crafté n'est pas compté : ce sont ses propres ingrédients qu'on obtient.
export function spreadObtained(items: WorkshopItem[], itemId: number, quantity: number): ObtainedSpread {
  let remaining = quantity
  let required = 0
  const changes: ObtainedChange[] = []
  for (const ingredient of items.flatMap(item => baseIngredients(item.ingredients)).filter(entry => entry.item.id === itemId)) {
    const assigned = Math.min(remaining, ingredient.quantityRequired)
    remaining -= assigned
    required += ingredient.quantityRequired
    if (assigned !== ingredient.quantityObtained) changes.push({ id: ingredient.id, quantity: assigned })
  }
  return { required, obtained: quantity - remaining, changes }
}

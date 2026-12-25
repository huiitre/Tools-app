import { describe, expect, it } from 'vitest'
import type { Item } from '@/modules/Dofus/item/types/item.types'
import type { WorkshopItem, WorkshopItemIngredient } from '@/modules/Dofus/workshop/types/workshop.types'
import { spreadObtained } from './spreadObtained'
import { summarizeWorkshop } from './workshopSummary'

const zone = (name: string) => [{ area: { id: 1, assetId: 1, name }, subarea: { id: 1, areaId: 1, assetId: 1, name }, monsters: [], isPrimary: true }]
const item = (id: number, name: string, hasRecipe = false, area?: string) => ({ id, name, hasRecipe, farmZones: area ? zone(area) : [] }) as unknown as Item
const ing = (id: number, resource: Item, quantityRequired: number, quantityObtained: number, parentIngredientId?: number): WorkshopItemIngredient =>
  ({ id, workshopItemId: 1, item: resource, quantityRequired, quantityObtained, parentIngredientId })

const LAINE = item(10, 'Laine', false, 'Amakna'), PLANCHE = item(11, 'Planche', true), BOIS = item(12, 'Bois')

//* Deux objets partagent la laine ; la planche du premier est craftée (1/1) à partir de bois.
const ITEMS: WorkshopItem[] = [
  { id: 1, workshopId: 1, item: item(1, 'Cape', true), quantity: 1, ingredients: [ing(1, LAINE, 10, 4), ing(2, PLANCHE, 1, 1), ing(3, BOIS, 5, 0, 2)] },
  { id: 2, workshopId: 1, item: item(2, 'Coiffe', true), quantity: 1, ingredients: [ing(4, LAINE, 5, 5)] },
]
const PRICES: Record<number, number> = { 1: 500, 2: 100, 10: 10, 11: 90, 12: 20 }

describe('summarizeWorkshop', () => {
  it('regroupe les ressources par zone et chiffre achat, craft et meilleur prix', () => {
    const summary = summarizeWorkshop(ITEMS, id => PRICES[id] ?? 0, [])

    expect(summary).toMatchObject({ totalItems: 2, totalResources: 3, totalComplete: 1, totalMissing: 2, buyItemsCost: 600, craftCost: 250 })
    expect(summary.zones.map(({ name, percent }) => ({ name, percent }))).toEqual([{ name: 'Amakna', percent: 60 }, { name: 'Zone inconnue', percent: 17 }])
    expect(summary.resources.find(resource => resource.item === LAINE)).toMatchObject({ quantityRequired: 15, quantityObtained: 9, remainingToBuy: 6, totalCost: 60 })
    expect(summary.preview).toBeNull()
    expect(summarizeWorkshop(ITEMS, id => PRICES[id] ?? 0, [LAINE.id]).preview?.craftAdjusted).toBe(summary.craftAdjusted - 60)
  })
})

describe('spreadObtained', () => {
  it("remplit les objets dans l'ordre, plafonne au besoin et remet à zéro ce qui dépasse", () => {
    expect(spreadObtained(ITEMS, LAINE.id, 12)).toEqual({ required: 15, obtained: 12, changes: [{ id: 1, quantity: 10 }, { id: 4, quantity: 2 }] })
    expect(spreadObtained(ITEMS, LAINE.id, 3)).toEqual({ required: 15, obtained: 3, changes: [{ id: 1, quantity: 3 }, { id: 4, quantity: 0 }] })
    expect(spreadObtained(ITEMS, LAINE.id, 99).obtained).toBe(15)
  })

  it('ignore un ingrédient crafté', () => {
    expect(spreadObtained(ITEMS, PLANCHE.id, 1)).toEqual({ required: 0, obtained: 0, changes: [] })
  })
})

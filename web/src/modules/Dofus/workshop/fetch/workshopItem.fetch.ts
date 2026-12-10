import { Item } from '@/modules/Dofus/item/types/item.types'
import { WorkshopItem, WorkshopItemIngredient } from '@/modules/Dofus/workshop/types/workshop.types'
import { clientCoreDofus } from '@/services/axiosInstance'

export const useSearchCraftableItems = async (workshopId: number, query?: string): Promise<Item[]> => {
  const response = await clientCoreDofus.get(`/dofus/workshops/${workshopId}/items/search`, {
    params: { query }
  })
  return response.data
}

export const useAddItemsToWorkshop = async (workshopId: number, itemIds: number[]): Promise<WorkshopItem[]> => {
  const response = await clientCoreDofus.post(`/dofus/workshops/${workshopId}/items`, itemIds)
  return response.data
}

export const useDeleteWorkshopItem = async (workshopId: number, workshopItemId: number): Promise<void> => {
  return await clientCoreDofus.delete(`/dofus/workshops/${workshopId}/items/${workshopItemId}`)
}

export const useUpdateWorkshopItemQuantity = async (workshopId: number, workshopItemId: number, quantity: number): Promise<void> => {
  return await clientCoreDofus.patch(`/dofus/workshops/${workshopId}/items/${workshopItemId}/quantity/${quantity}`)
}

export const useCraftIngredient = async (workshopId: number, workshopItemId: number, ingredientId: number): Promise<WorkshopItemIngredient[]> => {
  const response = await clientCoreDofus.post(`/dofus/workshops/${workshopId}/items/${workshopItemId}/ingredients/${ingredientId}/craft`)
  return response.data
}

export const useUncraftIngredient = async (workshopId: number, ingredientId: number): Promise<void> => {
  return await clientCoreDofus.delete(`/dofus/workshops/${workshopId}/ingredients/${ingredientId}/crafted`)
}

export const useUpdateIngredientQuantityObtained = async (workshopId: number, ingredientId: number, quantityObtained: number): Promise<void> => {
  return await clientCoreDofus.patch(`/dofus/workshops/${workshopId}/ingredients/${ingredientId}/obtained/${quantityObtained}`)
}
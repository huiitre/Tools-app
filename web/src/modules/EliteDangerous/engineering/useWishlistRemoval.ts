import { ref } from 'vue'
import toast from '@/services/toast'
import { errorMessage } from '@/services/errorMessage'
import { useEngineeringPlanStore } from './store/engineeringPlan.store'
import type { CraftKey } from './types/engineering.types'

export const craftId = (craft: CraftKey): string => `${craft.kind}-${craft.target}-${craft.name}-${craft.grade}`

// Retrait de la wishlist, le même depuis elle et depuis l'ordre de passage. removing : ligne ou recette en cours de retrait.
export function useWishlistRemoval() {
  const store = useEngineeringPlanStore()
  const removing = ref<number | string | null>(null)

  async function removeLine(lineId: number) {
    removing.value = lineId
    try {
      await store.removeLine(lineId)
    } catch (error) {
      toast.error(errorMessage(error, 'Erreur lors du retrait de la ligne'))
    } finally {
      removing.value = null
    }
  }

  async function removeCraft(commanderFid: string, craft: CraftKey) {
    removing.value = craftId(craft)
    try {
      await store.saveCraftWish(commanderFid, craft, 0)
    } catch (error) {
      toast.error(errorMessage(error, 'Erreur lors du retrait de la recette'))
    } finally {
      removing.value = null
    }
  }

  return { removing, removeLine, removeCraft }
}

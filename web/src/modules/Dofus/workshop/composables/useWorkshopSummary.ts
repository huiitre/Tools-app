import { computed } from 'vue'
import { useWorkshopDetailStore } from '@/modules/Dofus/workshop/store/workshopDetail.store'
import { useWorkshopPriceCalculator } from '@/modules/Dofus/workshop/composables/useWorkshopPriceCalculator'
import type { WorkshopSummary } from '@/modules/Dofus/workshop/types/workshop.types'
import { summarizeWorkshop } from '@/modules/Dofus/workshop/utils/workshopSummary'

//* Résumé de l'atelier ouvert à l'écran.
export function useWorkshopSummary() {
  const workshopDetailStore = useWorkshopDetailStore()
  const { getUnitPrice } = useWorkshopPriceCalculator()

  const summary = computed<WorkshopSummary>(() =>
    summarizeWorkshop(workshopDetailStore.items, getUnitPrice, workshopDetailStore.previewedItemIds))

  return {
    summary
  }
}

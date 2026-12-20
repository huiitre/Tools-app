import { defineStore } from 'pinia'
import { ref } from 'vue'
import type { OrganicSampleScan, SamplingSeries, SurfacePosition } from '@/modules/EliteDangerous/exobiology/types/exobiology.types'
import { recordSample } from '@/modules/EliteDangerous/exobiology/utils/sampling'

// Prélèvement en cours et position du commandant à la surface : ce que la boussole affiche.
export const useSamplingStore = defineStore('eliteSampling', () => {
  const series = ref<SamplingSeries | null>(null)
  const position = ref<SurfacePosition | null>(null)

  function setPosition(next: SurfacePosition | null) {
    position.value = next
  }

  // Relu (live faux) : la position de l'époque est inconnue, le prélèvement compte sans point.
  function recordScan(scan: OrganicSampleScan, live: boolean) {
    series.value = recordSample(series.value, scan, live ? position.value : null)
  }

  // Mort : la série entamée est perdue.
  function abandonSeries() {
    series.value = null
  }

  function reset() {
    series.value = null
    position.value = null
  }

  return { series, position, setPosition, recordScan, abandonSeries, reset }
})

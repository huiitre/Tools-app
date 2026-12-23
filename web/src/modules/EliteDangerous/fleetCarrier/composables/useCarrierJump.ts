import { computed, onBeforeUnmount, onMounted, ref } from 'vue'
import type { CarrierJump, CarrierPosition } from '../types/fleetCarrier.types'
import { carrierJumpProgress } from '../utils/carrierJump'

// Avancement du saut, recalculé chaque seconde : le décompte avance seul, sur la page comme dans l'overlay.
export function useCarrierJump(jump: () => CarrierJump | null, position: () => CarrierPosition | null) {
  const now = ref(Date.now())
  let timer: ReturnType<typeof setInterval> | null = null
  onMounted(() => { timer = setInterval(() => { now.value = Date.now() }, 1000) })
  onBeforeUnmount(() => { if (timer) clearInterval(timer) })

  return computed(() => carrierJumpProgress(jump(), position(), now.value))
}

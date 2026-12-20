<script setup lang="ts">
import type { NextJump } from '@/modules/EliteDangerous/navigation/types/plottedRoute.types'
import type { FuelLevel } from '@/modules/EliteDangerous/ship/types/ship.types'
import type { CurrentSystem } from '@/modules/EliteDangerous/system/types/system.types'
import type { BodyExobiology, SamplingSeries, SurfacePosition, UnsoldReminder as UnsoldReminderData } from '@/modules/EliteDangerous/exobiology/types/exobiology.types'
import UnsoldReminder from '@/modules/EliteDangerous/exobiology/components/UnsoldReminder.vue'
import SamplingCompass from '@/modules/EliteDangerous/exobiology/components/SamplingCompass.vue'
import NextJumpView from '../components/NextJumpView.vue'
import SystemBodiesView from '../components/SystemBodiesView.vue'

// Au plus les deux tiers de l'écran (marge du cadre déduite) ; au-delà, la liste des astres défile.
const FRAME_MARGIN_PX = 24
const maxHeight = `${Math.round(window.screen.availHeight * 2 / 3) - FRAME_MARGIN_PX}px`

// Fenêtre d'overlay : tout arrive en props depuis la fenêtre principale (pas de store ici).
defineProps<{
  nextJump: NextJump | null
  fuel: FuelLevel | null
  system: CurrentSystem | null
  exobiology: Record<number, BodyExobiology>
  // Astres retenus par le filtre de la page.
  shownBodyIds: number[]
  jumping: boolean
  // Prélèvement en cours : boussole en tête, du premier prélèvement à l'analyse.
  sampling: SamplingSeries | null
  position: SurfacePosition | null
  nearbyBodyId: number | null
  // À quai d'une station Vista Genomics avec des analyses à vendre ; null sinon.
  unsold: UnsoldReminderData | null
}>()
</script>

<template>
  <div class="current-system-overlay" :style="{ maxHeight }">
    <template v-if="unsold">
      <UnsoldReminder :reminder="unsold" />
      <hr>
    </template>
    <template v-if="sampling">
      <SamplingCompass :series="sampling" :position="position" />
      <hr>
    </template>
    <template v-if="nextJump">
      <NextJumpView :next-jump="nextJump" :fuel="fuel" :jumping="jumping" />
      <hr>
    </template>
    <div class="bodies">
      <SystemBodiesView :system="system" :exobiology="exobiology" :shown-body-ids="shownBodyIds" :nearby-body-id="nearbyBodyId" />
    </div>
  </div>
</template>

<style lang="scss" scoped>
.current-system-overlay {
  display: flex;
  flex-direction: column;
  gap: 4px;
  // Largeur fixe : le contenu (types coupés, espèces) ne la fait plus varier.
  width: 470px;
  white-space: normal;
}

.bodies {
  flex: 1 1 auto;
  min-height: 0;
  overflow-y: auto;
  padding-right: 4px;

  &::-webkit-scrollbar { width: 5px; }
  &::-webkit-scrollbar-track { background: transparent; }
  &::-webkit-scrollbar-thumb { background: rgba(255, 255, 255, 0.25); border-radius: 10px; }
}

hr {
  margin: 2px 0;
  border: none;
  border-top: 1px solid rgba(255, 255, 255, 0.15);
}
</style>

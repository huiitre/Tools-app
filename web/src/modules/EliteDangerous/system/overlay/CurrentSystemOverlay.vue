<script setup lang="ts">
import type { NextJump } from '@/modules/EliteDangerous/navigation/types/plottedRoute.types'
import type { FuelLevel } from '@/modules/EliteDangerous/ship/types/ship.types'
import { computed, watch } from 'vue'
import { setGameTexts } from '@/modules/EliteDangerous/gameTexts/gameText'
import type { AtStake, CurrentSystem } from '@/modules/EliteDangerous/system/types/system.types'
import { formatCredits } from '@/modules/EliteDangerous/shared/utils/formatCredits'
import type { BodyExobiology, SamplingSeries, SurfacePosition, UnsoldReminder as UnsoldReminderData } from '@/modules/EliteDangerous/exobiology/types/exobiology.types'
import UnsoldReminder from '@/modules/EliteDangerous/exobiology/components/UnsoldReminder.vue'
import SamplingCompass from '@/modules/EliteDangerous/exobiology/components/SamplingCompass.vue'
import type { CarrierOverlayState } from '@/modules/EliteDangerous/fleetCarrier/types/fleetCarrier.types'
import CarrierOverlayBlock from '@/modules/EliteDangerous/fleetCarrier/components/CarrierOverlayBlock.vue'
import NextJumpView from '../components/NextJumpView.vue'
import SystemBodiesView from '../components/SystemBodiesView.vue'

// Au plus les deux tiers de l'écran (marge du cadre déduite) ; au-delà, la liste des astres défile.
const FRAME_MARGIN_PX = 24
const maxHeight = `${Math.round(window.screen.availHeight * 2 / 3) - FRAME_MARGIN_PX}px`

// Fenêtre d'overlay : tout arrive en props depuis la fenêtre principale (pas de store ici).
const props = defineProps<{
  // Textes du jeu utiles ici.
  texts: Record<string, string>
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
  atStake: AtStake | null
  gameRunning: boolean
  // null sans fleet carrier.
  carrier: CarrierOverlayState | null
}>()

watch(() => props.texts, setGameTexts, { immediate: true })

const plural = (count: number, word: string) => `${count} ${word}${count > 1 ? 's' : ''}`

// Chaque montant est masqué à zéro.
const stakes = computed(() => {
  const stake = props.atStake
  if (!stake) return []
  const parts = []
  if (stake.samplesCount > 0) parts.push({ icon: 'mdi-dna', label: 'Prélèvements', amount: formatCredits(stake.samplesTotal), count: plural(stake.samplesCount, 'analyse') })
  if (stake.discoveriesSystems > 0) parts.push({ icon: 'mdi-telescope', label: 'Découvertes', amount: formatCredits(stake.discoveriesTotal), count: plural(stake.discoveriesSystems, 'système') })
  return parts
})
</script>

<template>
  <div class="current-system-overlay" :style="{ maxHeight }">
    <CarrierOverlayBlock v-if="carrier" :carrier="carrier" />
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
    <hr>
    <div class="at-stake">
      <span class="game-state">
        <span :class="['dot', gameRunning ? 'on' : 'off']" aria-hidden="true" />
        {{ gameRunning ? 'En jeu' : 'Hors ligne' }}
      </span>
      <span v-for="stake in stakes" :key="stake.label" class="stake" :title="`${stake.label} à vendre`">
        <i :class="['mdi', stake.icon]" aria-hidden="true" /> {{ stake.amount }} <span class="count">· {{ stake.count }}</span>
      </span>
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
  // Au moins trois lignes d'astres (19 px chacune), même avec la boussole et le prochain saut au-dessus.
  min-height: calc(3 * 19px);
  overflow-y: auto;
  padding-right: 4px;

  &::-webkit-scrollbar { width: 5px; }
  &::-webkit-scrollbar-track { background: transparent; }
  &::-webkit-scrollbar-thumb { background: rgba(255, 255, 255, 0.25); border-radius: 10px; }
}

.at-stake {
  display: flex;
  align-items: center;
  gap: 0.9rem;
  flex: none;
  font-size: 0.85em;
  white-space: nowrap;

  .game-state { display: inline-flex; align-items: center; gap: 0.35rem; font-weight: 600; }
  .dot { width: 8px; height: 8px; border-radius: 50%; }
  .dot.on { background: #2ecc71; }
  .dot.off { background: #e74c3c; }
  .stake { opacity: 0.75; font-variant-numeric: tabular-nums; }
  .count { opacity: 0.7; }
}

hr {
  margin: 2px 0;
  border: none;
  border-top: 1px solid rgba(255, 255, 255, 0.15);
}
</style>

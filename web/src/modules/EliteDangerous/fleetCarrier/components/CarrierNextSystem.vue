<script setup lang="ts">
import { computed } from 'vue'
import { copyText } from '@/modules/EliteDangerous/itinerary/utils/itineraryClipboard'
import type { CarrierRoute } from '../types/fleetCarrier.types'
import { formatLy, formatTonnes, nextCarrierStep } from '../utils/carrierRoute'

// Prochain système de l'itinéraire, à copier depuis le haut de la page ; rien sans itinéraire.
const props = defineProps<{ route: CarrierRoute | null }>()

const next = computed(() => nextCarrierStep(props.route))
</script>

<template>
  <div v-if="route && next" class="next-system">
    <span class="muted">Prochain système · étape {{ route.currentIndex + 1 }} / {{ route.steps.length - 1 }}</span>
    <button type="button" title="Copier le nom du système" @click="copyText(next.step.systemName)">
      {{ next.step.systemName }} <i class="mdi mdi-content-copy" aria-hidden="true" />
    </button>
    <span class="detail">
      {{ formatLy(next.step.distanceLy) }}<template v-if="next.tritium"> · {{ formatTonnes(next.tritium.needed) }} de tritium</template>
    </span>
  </div>
</template>

<style lang="scss" scoped>
.next-system {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: 0.15rem;
  padding-left: 1.25rem;
  border-left: 3px solid var(--pico-primary);
}

button {
  width: auto;
  margin: 0;
  padding: 0;
  background: none;
  border: none;
  color: inherit;
  font-size: 1.2rem;
  font-weight: 700;
  line-height: 1.4;
  cursor: copy;

  .mdi { color: var(--pico-primary); font-size: 0.95rem; }
  &:hover { color: var(--pico-primary); }
}

.detail { font-size: 0.85rem; font-variant-numeric: tabular-nums; }
</style>

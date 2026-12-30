<script setup lang="ts">
import { computed, onMounted, onUnmounted } from 'vue'
import { useEddnStore } from '../store/eddn.store'
import { sparklinePoints } from '../utils/sparkline'
import type { EddnState } from '../types/eddn.types'

// Débit d'EDDN dans l'en-tête d'Elite. Un clic coupe ou reprend la réception sur ce poste.
const CURVE_WIDTH = 60
const CURVE_HEIGHT = 16

const DESCRIPTIONS: Record<EddnState, string> = {
  off: 'Réception coupée sur ce poste. Cliquer pour la reprendre.',
  stopped: 'Écoute coupée sur le serveur par un administrateur.',
  silent: 'Plus aucun message pour le moment.',
  live: 'Données partagées en direct par les joueurs. Cliquer pour couper la réception sur ce poste.',
}

const eddn = useEddnStore()

const points = computed(() => sparklinePoints(eddn.activity?.history ?? [], CURVE_WIDTH, CURVE_HEIGHT))
const label = computed(() => {
  if (eddn.state === 'off') return 'EDDN coupé'
  if (eddn.state === 'stopped') return 'EDDN arrêté'
  return `EDDN ${(eddn.activity?.messagesPerMinute ?? 0).toLocaleString('fr-FR')}/min`
})

onMounted(eddn.start)
onUnmounted(eddn.stop)
</script>

<template>
  <button
    v-if="eddn.activity?.available"
    type="button"
    class="eddn-indicator"
    :class="eddn.state"
    :title="DESCRIPTIONS[eddn.state]"
    :aria-pressed="eddn.receiving"
    @click="eddn.toggleReceiving"
  >
    <span class="dot" aria-hidden="true" />
    <span class="label">{{ label }}</span>
    <svg
      v-if="points && (eddn.state === 'live' || eddn.state === 'silent')"
      :viewBox="`0 -1 ${CURVE_WIDTH} ${CURVE_HEIGHT + 2}`"
      :width="CURVE_WIDTH"
      :height="CURVE_HEIGHT + 2"
      aria-hidden="true"
    >
      <polyline :points="points" />
    </svg>
  </button>
</template>

<style lang="scss" scoped>
.eddn-indicator {
  display: flex;
  align-items: center;
  gap: 0.4rem;
  width: auto;
  margin: 0;
  padding: 0.25rem 0.6rem;
  background: transparent;
  border: 0;
  color: var(--pico-muted-color);
  font-size: 0.8rem;
  font-variant-numeric: tabular-nums;
  white-space: nowrap;

  &:hover { color: inherit; }
}

.dot {
  width: 0.5rem;
  height: 0.5rem;
  border-radius: 50%;
  background: var(--pico-muted-color);

  .live & { background: var(--pico-ins-color); }
  .silent & { background: #d97706; }
}

polyline {
  fill: none;
  stroke: var(--pico-primary);
  stroke-width: 1.5;
  stroke-linejoin: round;
}

@media (max-width: 768px) {
  svg { display: none; }
}
</style>

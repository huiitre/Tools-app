<script setup lang="ts">
import type { CarrierRange, CarrierRanges } from '../types/fleetCarrier.types'
import { formatLy } from '../utils/carrierRoute'

// Distance maximale à l'instant, en haut de la page ; une vraie route, moins droite, porte un peu moins loin.
defineProps<{ range: CarrierRanges }>()

const jumps = ({ jumps }: CarrierRange) => `${jumps} saut${jumps > 1 ? 's' : ''}`
</script>

<template>
  <div class="range" title="Maximum en ligne droite, avec des sauts de 500 al">
    <span class="muted">Distance maximale</span>
    <strong>≈ {{ formatLy(range.tank.distanceLy) }}</strong>
    <span class="detail">réservoir seul · {{ jumps(range.tank) }}</span>
    <span v-if="range.withHold" class="detail">avec la soute : <b>≈ {{ formatLy(range.withHold.distanceLy) }}</b> · {{ jumps(range.withHold) }}</span>
  </div>
</template>

<style lang="scss" scoped>
.range {
  display: flex;
  flex-direction: column;
  gap: 0.15rem;
  padding-left: 1.25rem;
  border-left: 3px solid var(--pico-primary);
  font-variant-numeric: tabular-nums;

  strong { font-size: 1.2rem; line-height: 1.4; }
}

.detail { font-size: 0.85rem; }
</style>

<script setup lang="ts">
import { computed } from 'vue'
import { useCarrierJump } from '../composables/useCarrierJump'
import type { CarrierJump, CarrierPosition } from '../types/fleetCarrier.types'
import { formatCountdown, PHASE_COLORS, PHASE_LABELS } from '../utils/carrierJump'

// Saut du carrier et son décompte, en tête de la page.
const props = defineProps<{
  jump: CarrierJump | null
  position: CarrierPosition | null
}>()

const progress = useCarrierJump(() => props.jump, () => props.position)
const destination = computed(() => progress.value.phase === 'ready' || progress.value.phase === 'cooldown' ? null : props.jump?.systemName ?? null)
</script>

<template>
  <div class="jump-status" :style="{ '--phase-color': PHASE_COLORS[progress.phase] }">
    <i class="mdi mdi-ferry" aria-hidden="true" />
    <span class="label">{{ PHASE_LABELS[progress.phase] }}<template v-if="destination"> · {{ destination }}</template></span>
    <strong v-if="progress.remainingMs !== null" class="countdown">{{ formatCountdown(progress.remainingMs) }}</strong>
  </div>
</template>

<style lang="scss" scoped>
.jump-status {
  display: flex;
  align-items: center;
  gap: 0.5rem;
}

.mdi, .countdown { color: var(--phase-color); }

.label {
  min-width: 0;
  line-height: 1.4;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.countdown { margin-left: auto; font-variant-numeric: tabular-nums; }
</style>

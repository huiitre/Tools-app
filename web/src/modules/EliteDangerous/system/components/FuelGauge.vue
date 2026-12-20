<script setup lang="ts">
import { computed } from 'vue'
import type { FuelLevel } from '@/modules/EliteDangerous/ship/types/ship.types'
import { formatTons } from '../bodyLabels'

// Réservoir principal en barre : vert, orange sous 50 %, rouge sous 25 %.
const props = defineProps<{ fuel: FuelLevel }>()

const percent = computed(() => props.fuel.capacity ? Math.round(Math.min(100, props.fuel.main / props.fuel.capacity * 100)) : null)
const risk = computed(() => percent.value === null ? '' : percent.value < 25 ? 'low' : percent.value < 50 ? 'mid' : 'ok')
</script>

<template>
  <span class="fuel-gauge" :class="risk" :title="`Carburant : ${formatTons(fuel.main)} t`">
    <i class="mdi mdi-gas-station" aria-hidden="true" />
    <template v-if="percent !== null">
      <span class="bar"><span class="fill" :style="{ width: `${percent}%` }" /></span>
      <span class="value">{{ percent }} %</span>
    </template>
    <span v-else class="value">{{ formatTons(fuel.main) }} t</span>
  </span>
</template>

<style lang="scss" scoped>
.fuel-gauge {
  --fuel-colour: #3ecf8e;
  display: inline-flex;
  align-items: center;
  gap: 0.3rem;
  font-variant-numeric: tabular-nums;

  &.mid { --fuel-colour: #f5c542; }
  &.low { --fuel-colour: #e5484d; }
}

.mdi { color: var(--fuel-colour); }

.bar {
  width: 4.5em;
  height: 6px;
  overflow: hidden;
  background: rgba(255, 255, 255, 0.15);
  border-radius: 3px;
}

.fill {
  display: block;
  height: 100%;
  background: var(--fuel-colour);
  border-radius: 3px;
}

.value {
  font-size: 0.85em;
  opacity: 0.8;
}
</style>

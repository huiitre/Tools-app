<script setup lang="ts">
import { computed } from 'vue'
import type { WeightLog } from '../types/weightLogs.types'
import { formatDelta, formatLogDate, formatMeasure } from '../utils/weightLogs.utils'

// Pesées de la plus récente à la plus ancienne, avec l'écart depuis la précédente.
const props = defineProps<{ weightLogs: WeightLog[]; limit?: number }>()
const emit = defineEmits<{ (e: 'edit', weightLog: WeightLog): void }>()

const rows = computed(() => props.weightLogs.slice(0, props.limit).map((weightLog, index) => {
  const previous = props.weightLogs[index + 1]
  return { weightLog, delta: previous ? weightLog.weight - previous.weight : null }
}))
</script>

<template>
  <div class="weight-list">
    <button v-for="row in rows" :key="row.weightLog.id" type="button" title="Modifier ou supprimer" @click="emit('edit', row.weightLog)">
      <span class="date">{{ formatLogDate(row.weightLog.logDate) }}</span>
      <span v-if="row.weightLog.waistCm !== null" class="waist">{{ formatMeasure(row.weightLog.waistCm) }} cm</span>
      <span v-if="row.delta !== null" class="delta" :class="{ up: row.delta > 0, down: row.delta < 0 }">{{ formatDelta(row.delta) }}</span>
      <strong>{{ formatMeasure(row.weightLog.weight) }} kg</strong>
    </button>
  </div>
</template>

<style lang="scss" scoped>
.weight-list {
  display: flex;
  flex-direction: column;

  button {
    display: flex;
    align-items: baseline;
    gap: 0.75rem;
    margin: 0;
    padding: 0.6rem 0.25rem;
    background: transparent;
    border: 0;
    border-bottom: 1px solid var(--pico-muted-border-color);
    border-radius: 0;
    color: inherit;
    font-size: 0.875rem;
    text-align: left;
    font-variant-numeric: tabular-nums;

    &:hover strong { color: var(--pico-primary); }
  }
}

.date { flex: 1; min-width: 0; white-space: nowrap; color: var(--pico-muted-color); }
.waist { white-space: nowrap; color: var(--pico-muted-color); }
.delta { font-size: 0.8rem; }
.up { color: var(--pico-del-color); }
.down { color: var(--pico-ins-color); }
strong { min-width: 5rem; text-align: right; }
</style>

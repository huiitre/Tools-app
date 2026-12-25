<script setup lang="ts">
import type { ValueRange } from '../types/search.types'

// Minimum et maximum d'une valeur ; un champ vide ne filtre pas.
defineProps<{ label: string; unit: string; step?: string }>()
const range = defineModel<ValueRange>({ required: true })
</script>

<template>
  <div class="range">
    <span class="label">{{ label }} <small>({{ unit }})</small></span>
    <div class="inputs">
      <input v-model.number="range.min" type="number" min="0" :step="step ?? 'any'" placeholder="min" :aria-label="`${label}, minimum`">
      <input v-model.number="range.max" type="number" min="0" :step="step ?? 'any'" placeholder="max" :aria-label="`${label}, maximum`">
    </div>
  </div>
</template>

<style lang="scss" scoped>
.label { display: block; margin-bottom: 0.25rem; color: var(--pico-muted-color); font-size: 0.75rem; }
.inputs { display: grid; grid-template-columns: 1fr 1fr; gap: 0.3rem; }
input { height: 2rem; margin: 0; padding: 0 0.5rem; font-size: 0.8rem; }
</style>

<script setup lang="ts">
import { ITINERARY_TYPE_LABELS } from '../types/itinerary.types'
import type { ItineraryType } from '../types/itinerary.types'

defineProps<{ type: ItineraryType }>()
</script>

<template>
  <span class="type-badge">{{ ITINERARY_TYPE_LABELS[type] }}</span>
</template>

<style lang="scss" scoped>
.type-badge {
  flex-shrink: 0;
  padding: 0.1rem 0.45rem;
  border: 1px solid var(--pico-primary);
  border-radius: 0.75rem;
  color: var(--pico-primary);
  font-size: 0.7rem;
}
</style>

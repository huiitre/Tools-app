<script setup lang="ts">
import type { ItineraryEngineerStep } from '../types/itinerary.types'

defineProps<{ engineer: ItineraryEngineerStep }>()
</script>

<template>
  <div class="step-engineer">
    <div class="engineer-name">{{ engineer.name }}</div>
    <div v-for="(work, index) in engineer.works" :key="index" class="work">
      <span class="module">{{ work.module }}</span>
      <span>{{ work.name }}</span>
      <span class="muted">{{ work.grade ? `Grade ${work.grade}` : 'Effet expérimental' }}</span>
    </div>
  </div>
</template>

<style lang="scss" scoped>
.step-engineer {
  display: flex;
  flex-direction: column;
  gap: 0.35rem;
  padding: 0.6rem 0.9rem;
  border-top: 1px solid var(--pico-card-border-color);
  font-size: 0.82rem;
}

.engineer-name { font-weight: 600; }

.work {
  display: flex;
  flex-wrap: wrap;
  gap: 0.75rem;
}

.module { min-width: 11rem; font-weight: 500; }
.muted { color: var(--pico-muted-color); }
</style>

<script setup lang="ts">
import { computed } from 'vue'
import type { PlannedCarrierRoute } from '../types/fleetCarrier.types'
import { formatLy, formatTonnes } from '../utils/carrierRoute'
import { plannedStages } from '../utils/plannedStages'

// Route calculée, avant de la suivre : totaux, trajet par étape et tritium à racheter.
const props = defineProps<{ route: PlannedCarrierRoute }>()

const stages = computed(() => plannedStages(props.route.steps))
const restocks = computed(() => props.route.steps.filter(step => step.restockTonnes > 0))
const jumps = (count: number) => `${count} saut${count > 1 ? 's' : ''}`
</script>

<template>
  <div class="summary">
    <ul class="totals">
      <li><span>Trajet</span><strong>{{ jumps(route.jumps) }}</strong></li>
      <li><span>Distance</span><strong>{{ formatLy(Math.round(route.distanceLy)) }}</strong></li>
      <li><span>Tritium consommé</span><strong>≈ {{ formatTonnes(route.tritiumUsed) }}</strong></li>
      <li><span>À racheter en route</span><strong :class="{ short: route.tritiumToBuy > 0 }">{{ route.tritiumToBuy > 0 ? formatTonnes(route.tritiumToBuy) : 'Rien' }}</strong></li>
    </ul>

    <div class="lists">
      <section>
        <h5>De {{ route.steps[0].systemName }}</h5>
        <ol>
          <li v-for="(stage, index) in stages" :key="index">
            <strong>{{ stage.systemName }}</strong>
            <span class="muted">{{ jumps(stage.jumps) }} · {{ formatLy(Math.round(stage.distanceLy)) }}</span>
          </li>
        </ol>
      </section>
      <section v-if="restocks.length > 0">
        <h5>Où le tritium manquera</h5>
        <ul>
          <li v-for="step in restocks" :key="step.systemAddress">
            <span>{{ step.systemName }}<small v-if="step.hasIcyRing" class="muted" title="Tritium minable sur place"> · anneau glacé</small></span>
            <strong class="short">{{ formatTonnes(step.restockTonnes) }}</strong>
          </li>
        </ul>
      </section>
    </div>
  </div>
</template>

<style lang="scss" scoped>
.summary { display: grid; gap: 0.9rem; font-size: 0.85rem; font-variant-numeric: tabular-nums; }
ul, ol { margin: 0; padding: 0; }
li { margin: 0; list-style: none; }
h5 { margin: 0 0 0.35rem; font-size: 0.8rem; font-weight: 600; }

.totals {
  display: flex;
  flex-wrap: wrap;
  gap: 0.6rem 2rem;

  li { display: grid; gap: 0.1rem; }
  span { color: var(--pico-muted-color); font-size: 0.75rem; }
  strong { font-size: 1.1rem; }
}

.lists {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(17rem, 1fr));
  gap: 0.9rem 2rem;

  li { display: flex; flex-wrap: wrap; justify-content: space-between; gap: 0 1rem; padding: 0.25rem 0; border-bottom: 1px solid var(--pico-muted-border-color); }
}

.muted { color: var(--pico-muted-color); }
.short { color: #d9822b; }
</style>

<script setup lang="ts">
import { computed } from 'vue'
import type { ShipStatistics } from '../types/outfitting.types'
import { statisticGroups } from '../utils/shipStatistics'

// Fiche chiffrée d'un vaisseau équipé.
const props = defineProps<{ statistics: ShipStatistics; busy?: boolean }>()
const groups = computed(() => statisticGroups(props.statistics))
</script>

<template>
  <section class="card statistics" :class="{ busy }">
    <div v-for="group in groups" :key="group.title" class="group">
      <h4><i class="mdi" :class="group.icon" aria-hidden="true" />{{ group.title }}</h4>
      <dl>
        <div v-for="row in group.rows" :key="row.label">
          <dt>{{ row.label }}</dt>
          <dd :class="{ lacking: row.alert }">{{ row.value }}</dd>
        </div>
      </dl>
    </div>
  </section>
</template>

<style lang="scss" scoped>
@use './engineering.scss';

.busy { opacity: 0.6; }
.group + .group { margin-top: 0.8rem; }
dl { margin: 0; }

dl div {
  display: flex;
  align-items: baseline;
  justify-content: space-between;
  gap: 0.75rem;
  padding: 0.15rem 0;
  font-size: 0.78rem;
}

dt { color: var(--pico-muted-color); font-weight: 400; }
dd { margin: 0; text-align: right; font-variant-numeric: tabular-nums; white-space: nowrap; }
</style>

<script setup lang="ts">
import type { StationPlace } from '../types/powerplay.types'
import type { FoundPowerplaySystem } from '../store/powerplaySearch.store'
import PowerplaySystemRow from './PowerplaySystemRow.vue'

// Contacts de Puissance où passer avant ou après la tâche.
defineProps<{ title: string; systems: FoundPowerplaySystem[]; places: Map<number, StationPlace[]>; power: string }>()
</script>

<template>
  <section>
    <h3>{{ title }}</h3>
    <p v-if="systems.length === 0" class="muted">Aucun contact de Puissance connu.</p>
    <ul v-else>
      <PowerplaySystemRow
        v-for="item in systems"
        :key="item.system.systemAddress"
        :system="item.system"
        :distance="item.distance"
        :power="power"
        :offers="[]"
        :places="places.get(item.system.systemAddress) ?? []"
      />
    </ul>
  </section>
</template>

<style lang="scss" scoped>
h3 { margin: 0; font-size: 0.85rem; }
ul { max-height: 20rem; margin: 0; padding: 0; overflow-y: auto; }
.muted { margin: 0; color: var(--pico-muted-color); font-size: 0.78rem; }
</style>

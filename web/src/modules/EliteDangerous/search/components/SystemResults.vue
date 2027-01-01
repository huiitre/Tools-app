<script setup lang="ts">
import { useSystemSearchStore } from '../store/systemSearch.store'
import { useVisitsStore } from '../store/visits.store'
import type { SystemSearchResult } from '../types/search.types'
import { countLabel } from '../utils/countLabel'
import MatchingSystemRow from './MatchingSystemRow.vue'
import ResultsFrame from './ResultsFrame.vue'

defineProps<{ result: SystemSearchResult }>()
const store = useSystemSearchStore()
const visits = useVisitsStore()

function choose(which: 'all' | 'unvisited' | 'none') {
  store.chooseAll(system => which === 'all' || (which === 'unvisited' && !visits.hasVisited(system.id64)))
}
</script>

<template>
  <ResultsFrame
    :store="store"
    :systems="result.systems"
    :title="countLabel(result.systems.length, 'système')"
    :shown="result.systems.length"
    :total="result.total"
    :selection="countLabel(store.chosenSystems.length, 'système')"
    empty="Aucun système ne correspond : agrandis le rayon ou retire un critère."
    @choose="choose"
  >
    <MatchingSystemRow v-for="system in result.systems" :key="system.id64" :system="system" />
  </ResultsFrame>
</template>

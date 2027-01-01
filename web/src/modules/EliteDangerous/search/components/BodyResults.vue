<script setup lang="ts">
import { computed } from 'vue'
import toast from '@/services/toast'
import { useBodySearchStore } from '../store/bodySearch.store'
import { useVisitsStore } from '../store/visits.store'
import type { BodySearchResult } from '../types/search.types'
import { countLabel } from '../utils/countLabel'
import FoundSystemRow from './FoundSystemRow.vue'
import ResultsFrame from './ResultsFrame.vue'
import { errorMessage } from '@/services/errorMessage'

defineProps<{ result: BodySearchResult }>()
const store = useBodySearchStore()
const visits = useVisitsStore()
const chosenBodyCount = computed(() => store.chosenSystems.reduce((sum, system) => sum + system.bodies.length, 0))

function choose(which: 'all' | 'unvisited' | 'none') {
  store.chooseAll(system => which === 'all' || (which === 'unvisited' && !visits.hasVisited(system.id64)))
}

async function checkFootfalls() {
  try {
    const removed = await store.checkFootfalls()
    if (removed === null) toast.warning('Vérification arrêtée : relance-la pour les planètes restantes')
    else toast.success(removed > 0 ? `${countLabel(removed, 'planète')} déjà foulée${removed > 1 ? 's' : ''}, décochée${removed > 1 ? 's' : ''}` : 'Aucune planète déjà foulée')
  } catch (error) {
    toast.error(errorMessage(error, 'Vérification impossible pour le moment'))
  }
}
</script>

<template>
  <ResultsFrame
    :store="store"
    :systems="result.systems"
    :title="`${countLabel(result.bodyCount, 'astre')} dans ${countLabel(result.systems.length, 'système')}`"
    :shown="result.bodyCount"
    :total="result.total"
    :selection="`${countLabel(store.chosenSystems.length, 'système')}, ${countLabel(chosenBodyCount, 'astre')}`"
    empty="Aucun astre ne correspond : agrandis le rayon ou retire un critère."
    visited-note=", décochés d'avance"
    @choose="choose"
  >
    <FoundSystemRow v-for="system in result.systems" :key="system.id64" :system="system" />
    <template #actions>
      <button v-if="store.footfallProgress" type="button" class="secondary" @click="store.stopFootfalls">
        Arrêter ({{ store.footfallProgress.done }} / {{ store.footfallProgress.total }})
      </button>
      <button
        v-else
        type="button"
        class="secondary"
        title="Demande à EDGalaxyData si quelqu'un a déjà posé le pied sur chaque planète choisie"
        :disabled="chosenBodyCount === 0"
        @click="checkFootfalls"
      >
        Vérifier le ×5
      </button>
    </template>
  </ResultsFrame>
</template>

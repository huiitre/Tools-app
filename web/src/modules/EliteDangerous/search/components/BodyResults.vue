<script setup lang="ts">
import { computed, ref } from 'vue'
import toast from '@/services/toast'
import { useAuthStore } from '@/modules/Auth/auth.store'
import { RoleCode } from '@/modules/Auth/types/auth.types'
import { useBodySearchStore } from '../store/bodySearch.store'
import { useVisitsStore } from '../store/visits.store'
import type { BodySearchResult } from '../types/search.types'
import CreateItineraryDialog from './CreateItineraryDialog.vue'
import FoundSystemRow from './FoundSystemRow.vue'
import { errorMessage } from '@/services/errorMessage'

const props = defineProps<{ result: BodySearchResult }>()
const store = useBodySearchStore()
const visits = useVisitsStore()
const canCreate = computed(() => useAuthStore().hasModuleAccess('elite_dangerous', RoleCode.USER))
const showCreateDialog = ref(false)

const visitedCount = computed(() => props.result.systems.filter(system => visits.hasVisited(system.id64)).length)
const chosenBodyCount = computed(() => store.chosenSystems.reduce((sum, system) => sum + system.bodies.length, 0))
// Spansh ne compte pas au-delà.
const COUNT_LIMIT = 10_000
const totalLabel = computed(() => `${props.result.total >= COUNT_LIMIT ? 'plus de ' : ''}${props.result.total.toLocaleString('fr-FR')}`)
const count = (value: number, word: string) => `${value.toLocaleString('fr-FR')} ${word}${value > 1 ? 's' : ''}`

async function checkFootfalls() {
  try {
    const removed = await store.checkFootfalls()
    if (removed === null) toast.warning('Vérification arrêtée : relance-la pour les planètes restantes')
    else toast.success(removed > 0 ? `${count(removed, 'planète')} déjà foulée${removed > 1 ? 's' : ''}, décochée${removed > 1 ? 's' : ''}` : 'Aucune planète déjà foulée')
  } catch (error) {
    toast.error(errorMessage(error, 'Vérification impossible pour le moment'))
  }
}
</script>

<template>
  <section class="results">
    <header>
      <div>
        <strong>{{ count(result.bodyCount, 'astre') }} dans {{ count(result.systems.length, 'système') }}</strong>
        <small v-if="result.total > result.bodyCount" class="warning"> sur {{ totalLabel }} trouvés : réduis le rayon ou resserre les critères</small>
        <small v-if="visitedCount > 0"> · {{ count(visitedCount, 'système') }} déjà visité{{ visitedCount > 1 ? 's' : '' }}, décoché{{ visitedCount > 1 ? 's' : '' }} d'avance</small>
      </div>
      <div v-if="result.systems.length > 0" class="options">
        <button type="button" class="option" @click="store.chooseAll(() => true)">Tout cocher</button>
        <button v-if="visitedCount > 0" type="button" class="option" @click="store.chooseAll(system => !visits.hasVisited(system.id64))">Non visités</button>
        <button type="button" class="option" @click="store.chooseAll(() => false)">Tout décocher</button>
      </div>
    </header>

    <p v-if="result.systems.length === 0" class="muted">Aucun astre ne correspond : agrandis le rayon ou retire un critère.</p>
    <ul v-else>
      <FoundSystemRow v-for="system in result.systems" :key="system.id64" :system="system" />
    </ul>

    <footer v-if="result.systems.length > 0">
      <span>{{ count(store.chosenSystems.length, 'système') }}, {{ count(chosenBodyCount, 'astre') }}</span>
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
      <button v-if="canCreate" type="button" :disabled="chosenBodyCount === 0" @click="showCreateDialog = true">Créer l'itinéraire</button>
    </footer>

    <CreateItineraryDialog v-if="showCreateDialog" @close="showCreateDialog = false" />
  </section>
</template>

<style lang="scss" scoped>
@use '../../engineering/components/engineering.scss';

header { display: flex; flex-wrap: wrap; align-items: center; justify-content: space-between; gap: 0.5rem 1rem; margin-bottom: 0.6rem; font-size: 0.85rem; }
small, .muted { color: var(--pico-muted-color); font-size: 0.78rem; }
small.warning { color: #d9a514; }
ul { margin: 0; padding: 0; }

footer {
  position: sticky;
  bottom: 0;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 0.5rem;
  padding: 0.6rem 0;
  font-size: 0.82rem;
  background: var(--pico-card-background-color);
  border-top: 1px solid var(--pico-muted-border-color);

  span { margin-right: auto; }
  button { width: auto; margin: 0; padding: 0.4rem 1rem; font-size: 0.82rem; }
}
</style>

<script setup lang="ts">
import { computed, ref } from 'vue'
import { useAuthStore } from '@/modules/Auth/auth.store'
import { RoleCode } from '@/modules/Auth/types/auth.types'
import type { SearchPageStore } from '../store/searchPage.types'
import { useVisitsStore } from '../store/visits.store'
import type { ResultSystem } from '../types/search.types'
import { countLabel } from '../utils/countLabel'
import CreateItineraryDialog from './CreateItineraryDialog.vue'

// Cadre d'une liste de systèmes trouvés : titre, choix, création d'un itinéraire. Les lignes viennent de chaque recherche.
// shown, total : ce qui est rendu et ce qui correspond. visitedNote : ce que la recherche fait des systèmes déjà visités.
const props = defineProps<{
  store: SearchPageStore
  systems: ResultSystem[]
  title: string
  shown: number
  total: number
  selection: string
  empty: string
  visitedNote?: string
}>()
const emit = defineEmits<{ choose: [which: 'all' | 'unvisited' | 'none'] }>()
const visits = useVisitsStore()
const canCreate = computed(() => useAuthStore().hasModuleAccess('elite_dangerous', RoleCode.USER))
const showCreateDialog = ref(false)

const visitedCount = computed(() => props.systems.filter(system => visits.hasVisited(system.id64)).length)
// Spansh ne compte pas au-delà.
const COUNT_LIMIT = 10_000
const totalLabel = computed(() => `${props.total >= COUNT_LIMIT ? 'plus de ' : ''}${props.total.toLocaleString('fr-FR')}`)
</script>

<template>
  <section class="results">
    <header>
      <div>
        <strong>{{ title }}</strong>
        <small v-if="total > shown" class="warning"> sur {{ totalLabel }} trouvés : réduis le rayon ou resserre les critères</small>
        <small v-if="visitedCount > 0"> · {{ countLabel(visitedCount, 'système') }} déjà visité{{ visitedCount > 1 ? 's' : '' }}{{ visitedNote }}</small>
      </div>
      <div v-if="systems.length > 0" class="options">
        <button type="button" class="option" @click="emit('choose', 'all')">Tout cocher</button>
        <button v-if="visitedCount > 0" type="button" class="option" @click="emit('choose', 'unvisited')">Non visités</button>
        <button type="button" class="option" @click="emit('choose', 'none')">Tout décocher</button>
      </div>
    </header>

    <p v-if="systems.length === 0" class="muted">{{ empty }}</p>
    <ul v-else><slot /></ul>

    <footer v-if="systems.length > 0">
      <span>{{ selection }}</span>
      <slot name="actions" />
      <button v-if="canCreate" type="button" :disabled="store.chosenSystems.length === 0" @click="showCreateDialog = true">Créer l'itinéraire</button>
    </footer>

    <CreateItineraryDialog v-if="showCreateDialog" :store="store" @close="showCreateDialog = false" />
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
  :slotted(button), button { width: auto; margin: 0; padding: 0.4rem 1rem; font-size: 0.82rem; }
}
</style>

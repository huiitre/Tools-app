<script setup lang="ts">
import { onMounted, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { ApiException } from '@/services/ApiException'
import toast from '@/services/toast'
import BodyCriteriaForm from './components/BodyCriteriaForm.vue'
import BodyResults from './components/BodyResults.vue'
import SavedSearchesBar from './components/SavedSearchesBar.vue'
import { useNavigationStore } from '@/modules/EliteDangerous/navigation/store/navigation.store'
import { useBodySearchStore } from './store/bodySearch.store'

const store = useBodySearchStore()
const navigation = useNavigationStore()
const route = useRoute()
const router = useRouter()

async function search() {
  if (!store.origin) {
    toast.warning('Indique un système de départ')
    return
  }
  try {
    await store.run()
  } catch (error) {
    toast.error(error instanceof ApiException ? error.message : 'Erreur lors de la recherche')
  }
}

// Bouton du site : la recherche demandée est ouverte et lancée. L'adresse est vidée, un rechargement ne la relance pas.
async function openRequested() {
  const code = route.query.search
  if (typeof code !== 'string') return
  await router.replace({ query: {} })
  const requested = store.searches.find(search => search.code === code)
  if (!requested) {
    toast.warning("Cette recherche n'existe plus")
    return
  }
  store.applySearch(requested)
  await search()
}

// Page ouverte avant la fin de la lecture du journal : le départ se remplit dès que la position est connue, une seule fois.
store.prefillOrigin()
if (!navigation.currentSystem) watch(() => navigation.currentSystem, store.prefillOrigin, { once: true })

onMounted(async () => {
  try {
    await store.loadSearches()
  } catch {
    toast.error('Erreur lors du chargement des recherches enregistrées')
    return
  }
  await openRequested()
})
</script>

<template>
  <div class="page">
    <section class="card">
      <SavedSearchesBar />
      <BodyCriteriaForm @search="search" />
    </section>
    <section v-if="store.result" class="card">
      <BodyResults :result="store.result" />
    </section>
  </div>
</template>

<style lang="scss" scoped>
.page { display: grid; gap: 0.75rem; }

.card {
  display: grid;
  gap: 0.9rem;
  min-width: 0;
  padding: 0.9rem 1rem;
  background: var(--pico-card-background-color);
  border: 1px solid var(--pico-muted-border-color);
  border-radius: var(--pico-border-radius);
}
</style>

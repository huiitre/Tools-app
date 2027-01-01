<script setup lang="ts">
import BodyCriteriaForm from './components/BodyCriteriaForm.vue'
import BodyResults from './components/BodyResults.vue'
import SavedSearchesBar from './components/SavedSearchesBar.vue'
import { useBodySearchStore } from './store/bodySearch.store'
import { useSearchPage } from './useSearchPage'

const store = useBodySearchStore()
const { search } = useSearchPage(store)
</script>

<template>
  <div class="page">
    <section class="card">
      <SavedSearchesBar :store="store" what="Corps célestes" />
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

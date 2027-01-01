<script setup lang="ts">
import SystemCriteriaForm from './components/SystemCriteriaForm.vue'
import SystemResults from './components/SystemResults.vue'
import SavedSearchesBar from './components/SavedSearchesBar.vue'
import { useSystemSearchStore } from './store/systemSearch.store'
import { useSearchPage } from './useSearchPage'

const store = useSystemSearchStore()
const { search } = useSearchPage(store)
</script>

<template>
  <div class="page">
    <section class="card">
      <SavedSearchesBar :store="store" what="Systèmes" />
      <SystemCriteriaForm @search="search" />
    </section>
    <section v-if="store.result" class="card">
      <SystemResults :result="store.result" />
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

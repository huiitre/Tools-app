<script setup lang="ts">
import { searchRoutes } from './search.routes'

// Une seule page « Recherche », un sous-onglet par type de recherche.
const tabs = searchRoutes[0].children
</script>

<template>
  <div class="search-page">
    <nav class="tabs" aria-label="Type de recherche">
      <router-link v-for="tab in tabs" :key="tab.name" :to="{ name: tab.name }" class="tab" active-class="active">
        <i class="mdi" :class="tab.meta.icon" aria-hidden="true" /> {{ tab.meta.label }}
      </router-link>
    </nav>
    <router-view />
  </div>
</template>

<style lang="scss" scoped>
.search-page { display: grid; gap: 0.75rem; padding: 1rem; }
.tabs { display: flex; flex-wrap: wrap; justify-content: flex-start; gap: 0.3rem; }

.tab {
  padding: 0.3rem 0.7rem;
  color: var(--pico-muted-color);
  font-size: 0.82rem;
  text-decoration: none;
  border: 1px solid var(--pico-muted-border-color);
  border-radius: var(--pico-border-radius);

  &:hover { color: var(--pico-color); }
  &.active { color: var(--pico-color); border-color: var(--pico-primary); }
}
</style>

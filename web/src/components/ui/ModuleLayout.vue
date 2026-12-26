<script setup lang="ts">
import { useSlots } from 'vue'
import { useRoute } from 'vue-router'
import type { RouteMeta } from 'vue-router'

// Cadre commun à tous les modules : en-tête sur toute la largeur, page unique (slot) ou routes enfants avec les mêmes marges.
const hasSinglePage = !!useSlots().default
const singlePageMeta = useRoute().meta

function pageClasses(meta?: RouteMeta) {
  return [meta?.pageWidth, { fit: meta?.pageFit }]
}
</script>

<template>
  <div class="module-layout">
    <slot name="header" />
    <section class="module-content">
      <div v-if="hasSinglePage" class="module-page" :class="pageClasses(singlePageMeta)">
        <slot />
      </div>
      <router-view v-else v-slot="{ Component, route }">
        <Transition name="module-page" mode="out-in">
          <!-- Une page par route enfant directe : changer de sous-onglet ne la recrée pas. -->
          <div v-if="Component" :key="String(route.matched[1]?.name)" class="module-page" :class="pageClasses(route.matched[1]?.meta)">
            <component :is="Component" />
          </div>
        </Transition>
      </router-view>
    </section>
  </div>
</template>

<style lang="scss" scoped>
.module-layout {
  display: flex;
  flex-direction: column;
  height: 100%;
}

.module-content {
  flex: 1;
  min-height: 0;
  overflow: auto;
}

.module-page {
  width: 100%;
  max-width: 1300px;
  margin: 0 auto;
  padding: 1rem 1.5rem;

  &.wide { max-width: none; }

  &.fit { height: 100%; }

  &.full {
    max-width: none;
    height: 100%;
    padding: 0;
  }
}

// Écran étroit : les blocs s'empilent, la page prend sa hauteur et défile.
@media (max-width: 768px) {
  .module-page:not(.full) { padding: 1rem; }
  .module-page.fit { height: auto; }
}

.module-page-enter-active,
.module-page-leave-active {
  transition: opacity 0.15s ease, transform 0.15s ease;
}

.module-page-enter-from,
.module-page-leave-to {
  opacity: 0;
  transform: translateY(4px);
}
</style>

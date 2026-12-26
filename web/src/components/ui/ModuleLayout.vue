<script setup lang="ts">
import { useSlots } from 'vue'

// Cadre commun à tous les modules : en-tête sur toute la largeur, puis la page avec les mêmes marges partout.
// Page unique : slot par défaut. Sinon, les routes enfants, chacune avec sa largeur (`meta.pageWidth`) :
// absente, centrée sur 1300 px ; `wide`, tout l'écran ; `full`, sans marge ni défilement commun (la page gère ses volets).
const hasSinglePage = !!useSlots().default
</script>

<template>
  <div class="module-layout">
    <slot name="header" />
    <section class="module-content">
      <div v-if="hasSinglePage" class="module-page">
        <slot />
      </div>
      <router-view v-else v-slot="{ Component, route }">
        <Transition name="module-page" mode="out-in">
          <!-- Une page par route enfant directe : changer de sous-onglet ne la recrée pas. -->
          <div v-if="Component" :key="String(route.matched[1]?.name)" class="module-page" :class="route.matched[1]?.meta.pageWidth">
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

  &.full {
    max-width: none;
    height: 100%;
    padding: 0;
  }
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

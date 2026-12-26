<script setup lang="ts">
import WorkshopSidebar from '@/modules/Dofus/workshop/components/WorkshopSidebar.vue'

</script>

<template>
  <main id="dofus-atelier">
    <WorkshopSidebar />

    <section class="content">
      <router-view :key="$route.fullPath" />
    </section>
  </main>
</template>

<style lang="scss" scoped>
#dofus-atelier {
  display: flex;
  min-height: 100%;
  background: var(--pico-background-color);
  color: var(--pico-color);
}

.content {
  flex: 1;
  min-width: 0;
  padding: 1rem 1.5rem;
}
</style>

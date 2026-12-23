<script setup lang="ts">
import { computed } from 'vue'
import GalaxyRegionMapBlock from './components/GalaxyRegionMapBlock.vue'
import { useNavigationStore } from '@/modules/EliteDangerous/navigation/store/navigation.store'

const navigation = useNavigationStore()
const position = computed(() => {
  const system = navigation.currentSystem
  return system ? { name: system.name, x: system.x, z: system.z } : null
})
</script>

<template>
  <div class="galaxy-page">
    <!-- Un bloc par sujet ; la carte des régions est le premier. -->
    <GalaxyRegionMapBlock :position="position" />
  </div>
</template>

<style lang="scss" scoped>
.galaxy-page {
  display: flex;
  flex-direction: column;
  gap: 0.75rem;
  width: 100%;
  max-width: 1300px;
  margin: 0 auto;
  padding: 1rem 1.5rem;
}
</style>

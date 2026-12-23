<script setup lang="ts">
import { computed, onMounted } from 'vue'
import GalaxyRegionMapBlock from './components/GalaxyRegionMapBlock.vue'
import { useFleetCarrierStore } from '@/modules/EliteDangerous/fleetCarrier/store/fleetCarrier.store'
import { mapCarrierOf } from './utils/mapCarrier'
import { useNavigationStore } from '@/modules/EliteDangerous/navigation/store/navigation.store'

const navigation = useNavigationStore()
const fleetCarrier = useFleetCarrierStore()
const position = computed(() => {
  const system = navigation.currentSystem
  return system ? { name: system.name, x: system.x, z: system.z } : null
})
const carrier = computed(() => fleetCarrier.carrier ? mapCarrierOf(fleetCarrier.carrier) : null)

onMounted(() => {
  // Carte utilisable sans le carrier : pas de message d'erreur.
  fleetCarrier.load().catch(e => console.warn('[GalaxyMap] Fleet carrier introuvable', e))
})
</script>

<template>
  <div class="galaxy-page">
    <!-- Un bloc par sujet ; la carte des régions est le premier. -->
    <GalaxyRegionMapBlock :position="position" :carrier="carrier" />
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

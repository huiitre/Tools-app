<script setup lang="ts">
import ModuleNav from '@/components/ui/ModuleNav.vue'
import EddnIndicator from '@/modules/EliteDangerous/eddn/components/EddnIndicator.vue'
import { useItineraryStore } from '@/modules/EliteDangerous/itinerary/store/itinerary.store'

const itinerary = useItineraryStore()

// Onglet déjà ouvert : retour à la liste des itinéraires.
function onReselect(name: string) {
  if (name === 'elite_dangerous_itinerary') itinerary.closeItinerary()
}
</script>

<template>
  <ModuleNav @reselect="onReselect">
    <template #end><EddnIndicator /></template>
  </ModuleNav>
</template>

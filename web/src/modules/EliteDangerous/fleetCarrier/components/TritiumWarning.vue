<script setup lang="ts">
import { computed } from 'vue'
import type { CarrierFuel, CarrierRouteStepView } from '../types/fleetCarrier.types'
import { formatTonnes } from '../utils/carrierRoute'

// Réservoir trop bas pour le prochain saut de l'itinéraire ; rien sinon.
const props = defineProps<{
  next: CarrierRouteStepView | null
  fuel: CarrierFuel | null
}>()

const missing = computed(() => {
  const tritium = props.next?.tritium
  return tritium && !tritium.sufficient && props.fuel ? { needed: tritium.needed, tank: props.fuel.tonnes, fromHold: tritium.fromHold } : null
})
</script>

<template>
  <div v-if="missing" class="tritium-warning" role="alert">
    <i class="mdi mdi-alert" aria-hidden="true" />
    Tritium insuffisant pour le prochain saut : {{ formatTonnes(missing.needed) }} nécessaires, {{ formatTonnes(missing.tank) }} au réservoir<template v-if="missing.fromHold">. Verse {{ formatTonnes(missing.fromHold) }} de la soute.</template>
  </div>
</template>

<style lang="scss" scoped>
.tritium-warning { color: #e5484d; font-weight: 600; }
</style>

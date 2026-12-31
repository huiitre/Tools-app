<script setup lang="ts">
import { computed } from 'vue'
import type { StationOffer, StationPlace } from '../types/powerplay.types'

const props = defineProps<{ station: StationOffer | StationPlace; systemName: string }>()

// « HIP 68036 B 2 a » dans HIP 68036 : « B 2 a », comme sur la carte du système.
const body = computed(() => {
  const name = props.station.bodyName
  return name?.startsWith(`${props.systemName} `) ? name.slice(props.systemName.length + 1) : name
})
</script>

<template>
  <span>
    <i class="mdi" :class="station.onGround ? 'mdi-earth' : 'mdi-space-station'" :title="station.onGround ? 'Base au sol' : 'Station spatiale'" aria-hidden="true" />
    {{ station.stationName }}<template v-if="station.onGround"> · au sol<template v-if="body">, astre {{ body }}</template></template>
  </span>
</template>

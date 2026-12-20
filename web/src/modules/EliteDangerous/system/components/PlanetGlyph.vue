<script setup lang="ts">
import { computed } from 'vue'

// Planète dessinée à la couleur de sa classe.
const props = defineProps<{
  planetClass: string | null
  size: number
}>()

const COLORS: Record<string, string> = {
  'Metal rich body': '#8c7b6b',
  'High metal content body': '#a3896f',
  'Rocky body': '#9c9086',
  'Icy body': '#d4e8f5',
  'Rocky ice body': '#b4c2cc',
  'Earthlike body': '#4fb37f',
  'Water world': '#3b8fdb',
  'Ammonia world': '#c9a24a',
  'Water giant': '#5aa8e0',
  'Water giant with life': '#5ac0c8',
  'Gas giant with water based life': '#7fc2a0',
  'Gas giant with ammonia based life': '#b8b86a',
  'Sudarsky class I gas giant': '#e0aa6e',
  'Sudarsky class II gas giant': '#eadab2',
  'Sudarsky class III gas giant': '#92b8da',
  'Sudarsky class IV gas giant': '#d99f79',
  'Sudarsky class V gas giant': '#c4876a',
  'Helium rich gas giant': '#dcd6c8',
  'Helium gas giant': '#e6e2da',
}

const color = computed(() => COLORS[props.planetClass ?? ''] ?? '#7d7d7d')
</script>

<template>
  <span class="planet" :style="{ '--size': `${size}px`, '--color': color }" />
</template>

<style lang="scss" scoped>
.planet {
  display: inline-block;
  flex-shrink: 0;
  width: var(--size);
  height: var(--size);
  border-radius: 50%;
  background: radial-gradient(circle at 35% 30%, color-mix(in srgb, var(--color) 55%, white) 0%, var(--color) 50%, color-mix(in srgb, var(--color) 45%, black) 100%);
}
</style>

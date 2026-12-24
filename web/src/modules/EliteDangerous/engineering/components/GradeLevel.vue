<script setup lang="ts">
// Grade atteint sur un module : « G5 », avec l'avancement tant qu'il n'est pas au maximum (« G4 60 % »).
defineProps<{ level: number; quality: number }>()
</script>

<template>
  <span class="level" :class="`g${level}`">G{{ level }}<small v-if="quality < 1"> {{ Math.round(quality * 100) }} %</small></span>
</template>

<style lang="scss" scoped>
@use './engineering.scss';

.level { color: var(--grade-color); font-weight: 600; white-space: nowrap; }
small { color: var(--pico-muted-color); font-size: 0.72rem; font-weight: 400; }
</style>

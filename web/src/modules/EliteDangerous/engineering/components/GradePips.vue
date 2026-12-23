<script setup lang="ts">
// Cinq segments de grade, comme en jeu : pleins jusqu'au grade atteint, le dernier rempli à sa qualité.
const props = defineProps<{ level: number; quality: number }>()

function fill(grade: number): number {
  if (grade < props.level) return 100
  if (grade === props.level) return Math.max(8, Math.round(props.quality * 100))
  return 0
}
</script>

<template>
  <span class="pips" :aria-label="`Grade ${level}, ${Math.round(quality * 100)} %`">
    <span v-for="grade in 5" :key="grade" class="pip" :class="`g${grade}`"><span :style="{ width: `${fill(grade)}%` }" /></span>
  </span>
</template>

<style lang="scss" scoped>
@use './engineering.scss';

.pips { display: inline-flex; gap: 2px; vertical-align: middle; }

.pip {
  width: 0.9rem;
  height: 0.3rem;
  overflow: hidden;
  border-radius: 2px;
  background: color-mix(in srgb, var(--pico-muted-color) 22%, transparent);

  > span { display: block; height: 100%; background: var(--grade-color); }
}
</style>

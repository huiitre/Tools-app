<script setup lang="ts">
import { computed } from 'vue'
import type { RouteStep } from '@/modules/EliteDangerous/navigation/types/plottedRoute.types'
import { isScoopable } from '@/modules/EliteDangerous/navigation/utils/nextJump'
import { starWord } from '../utils/starLook'

// Prochaines étoiles de la route, comme Elite Intel : vert = écopable, cercle rouge = non, bleu = étoile à neutrons.
const props = withDefaults(defineProps<{
  steps: RouteStep[]
  max?: number
}>(), { max: 10 })

const dots = computed(() => props.steps.slice(0, props.max).map(step => {
  const word = starWord(step.starClass, isScoopable(step.starClass))
  return { id64: step.id64, risk: word.risk, title: `${step.name} · ${word.label}` }
}))
</script>

<template>
  <ol v-if="dots.length" class="route-scoop-strip" aria-label="Prochaines étoiles de la route">
    <li v-for="dot in dots" :key="dot.id64" class="dot" :class="dot.risk" :title="dot.title">
      <span class="visually-hidden">{{ dot.title }}</span>
    </li>
  </ol>
</template>

<style lang="scss" scoped>
.route-scoop-strip {
  position: relative;
  display: inline-flex;
  align-items: center;
  gap: 6px;
  margin: 0;
  padding: 0;
  list-style: none;

  // Trait qui relie les étoiles.
  &::before {
    position: absolute;
    top: 50%;
    right: 4px;
    left: 4px;
    height: 1px;
    background: rgba(255, 255, 255, 0.3);
    content: '';
  }
}

.dot {
  position: relative;
  box-sizing: border-box;
  width: 9px;
  height: 9px;
  margin: 0;
  border-radius: 50%;

  &.ok { background: #3ecf8e; }
  &.warn { border: 2px solid #ff6b6b; background: #1b1b1b; }
  &.neutron { background: #5fd4ff; }
}

.visually-hidden {
  position: absolute;
  overflow: hidden;
  width: 1px;
  height: 1px;
  clip: rect(0 0 0 0);
  white-space: nowrap;
}
</style>

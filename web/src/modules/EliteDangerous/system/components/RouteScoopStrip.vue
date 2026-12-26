<script setup lang="ts">
import { computed } from 'vue'
import type { RouteStep } from '@/modules/EliteDangerous/navigation/types/plottedRoute.types'
import { isScoopable } from '@/modules/EliteDangerous/navigation/utils/nextJump'
import { starWord } from '../utils/starLook'
import StarDots from './StarDots.vue'

// Prochaines étoiles de la route tracée dans le jeu, comme Elite Intel.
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
  <StarDots :dots="dots" />
</template>

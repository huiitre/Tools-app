<script setup lang="ts">
import { computed } from 'vue'
import { isScoopable } from '@/modules/EliteDangerous/navigation/utils/nextJump'
import { starLabel } from '../bodyLabels'
import { starWord } from '../utils/starLook'

// Étoile près de laquelle on arrive : ce qu'elle change pour le vaisseau, mêmes mots et couleurs que le prochain saut.
// detailed : type d'étoile en toutes lettres au lieu de sa seule classe.
const props = defineProps<{ starClass: string; detailed?: boolean }>()

const word = computed(() => starWord(props.starClass, isScoopable(props.starClass)))
const text = computed(() => {
  if (!props.detailed) return `${props.starClass.split('_')[0]} ${word.value.label}`
  // « Étoile à neutrons », « Naine blanche (DA) » : le type dit déjà tout.
  const label = starLabel(props.starClass)
  return label.startsWith(word.value.label) ? label : `${label} · ${word.value.label}`
})
</script>

<template>
  <span class="arrival-star" :class="word.risk" :title="`Étoile d'arrivée, classe ${starClass}`">{{ text }}</span>
</template>

<style lang="scss" scoped>
.arrival-star {
  font-weight: 600;

  &.ok { color: #3ecf8e; }
  &.warn { color: #f5c542; }
  &.neutron { color: #5fd4ff; }
}
</style>

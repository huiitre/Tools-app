<script setup lang="ts">
import { copyText } from '@/modules/EliteDangerous/itinerary/utils/itineraryClipboard'

// Texte cliquable qui copie un nom de système ; simple texte si le système est inconnu.
defineProps<{ system: string | null; label: string }>()
</script>

<template>
  <button v-if="system" type="button" :title="`Copier le système : ${system}`" @click="copyText(system)">{{ label }}<i class="mdi mdi-content-copy" aria-hidden="true" /></button>
  <span v-else>{{ label }}</span>
</template>

<style lang="scss" scoped>
button {
  width: auto;
  margin: 0;
  padding: 0;
  color: inherit;
  font-size: inherit;
  font-weight: inherit;
  line-height: inherit;
  text-align: left;
  background: none;
  border: none;
  box-shadow: none;

  .mdi { margin-left: 0.25rem; color: var(--pico-muted-color); }
  &:hover { color: var(--pico-primary); }
}
</style>

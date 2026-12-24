<script setup lang="ts">
import type { Blueprint } from '../types/engineering.types'

// Choix d'un plan ou d'un expérimental. clearable : propose aussi « Aucun ».
defineProps<{ title: string; blueprints: Blueprint[]; selected: string | null; clearable?: boolean }>()
const emit = defineEmits<{ select: [blueprint: Blueprint | null] }>()
</script>

<template>
  <section>
    <h5>{{ title }}</h5>
    <div class="options">
      <button v-if="clearable" type="button" class="option" :class="{ active: selected === null }" @click="emit('select', null)">Aucun</button>
      <button
        v-for="candidate in blueprints"
        :key="candidate.name"
        type="button"
        class="option"
        :class="{ active: selected === candidate.name }"
        @click="emit('select', candidate)"
      >
        {{ candidate.name }}
      </button>
    </div>
  </section>
</template>

<style lang="scss" scoped>
@use './engineering.scss';
</style>

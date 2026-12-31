<script setup lang="ts">
import { computed } from 'vue'
import type { Readiness, WishlistLine } from '../types/engineering.types'
import { readinessView } from '../utils/readiness'

// Nom d'une amélioration, en vert si elle est faisable, en orange sinon, avec ce qui manque.
const props = defineProps<{ label: string; readiness: Readiness | null; lines: WishlistLine[] }>()

const state = computed(() => props.readiness && readinessView(props.readiness, props.lines))
</script>

<template>
  <span class="readiness">
    <span :class="state && (state.ready ? 'ready' : 'lacking')">
      <template v-if="state">
        <i class="mdi" :class="state.ready ? 'mdi-check-circle' : 'mdi-circle-outline'" aria-hidden="true" />
        <i v-if="state.needsTrades" class="mdi mdi-swap-horizontal" aria-hidden="true" />
      </template>
      {{ label }}<slot />
    </span>
    <small v-if="state" :class="state.ready ? 'ready' : 'lacking'" :title="state.detail ?? undefined">{{ state.text }}</small>
  </span>
</template>

<style lang="scss" scoped>
@use './engineering.scss';

.readiness { display: flex; flex-direction: column; min-width: 0; }
small { font-size: 0.75rem; }
</style>

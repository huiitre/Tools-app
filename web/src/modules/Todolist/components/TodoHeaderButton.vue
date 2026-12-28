<script setup lang="ts">
import { ref } from 'vue'

// Bouton de l'en-tête qui ouvre un panneau To-do, commun aux modules et à la To-do.
defineProps<{
  open: boolean
  label: string
  count?: number
}>()

const emit = defineEmits<{ toggle: [] }>()

const element = ref<HTMLButtonElement | null>(null)
defineExpose({ element })
</script>

<template>
  <button
    ref="element"
    type="button"
    class="todo-button"
    :class="{ open }"
    :aria-expanded="open"
    :aria-label="label"
    :title="label"
    @click="emit('toggle')"
  >
    <i class="mdi mdi-format-list-checks" aria-hidden="true" />
    <span v-if="count" class="count">{{ count }}</span>
  </button>
</template>

<style lang="scss" scoped>
.todo-button {
  flex: none;
  margin: 0;
  width: auto;
  height: 2rem;
  padding: 0 0.6rem;
  display: inline-flex;
  align-items: center;
  gap: 0.35rem;
  border: 0;
  border-radius: 8px;
  background: transparent;
  color: var(--pico-muted-color);
  font-size: 1.15rem;

  &:hover { background: color-mix(in srgb, var(--pico-muted-border-color) 45%, transparent); color: inherit; }
  &.open { color: var(--pico-primary); }
}

.count { font-size: 0.75rem; font-weight: 600; }
</style>

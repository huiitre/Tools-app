<script setup lang="ts">
import type { ModuleTab } from './moduleTabs.types'

// Sous-menu d'un module (onglets soulignés) : le même pour tous, pour changer son design en un seul endroit.
defineProps<{
  tabs: ModuleTab[]
  active: string
}>()

const emit = defineEmits<{ (e: 'select', key: string): void }>()
</script>

<template>
  <div class="module-tabs" role="tablist">
    <button
      v-for="tab in tabs"
      :key="tab.key"
      type="button"
      role="tab"
      :aria-selected="active === tab.key"
      :class="{ active: active === tab.key }"
      @click="emit('select', tab.key)"
    >
      <i v-if="tab.icon" :class="['mdi', tab.icon]" aria-hidden="true" /> {{ tab.label }}
    </button>
  </div>
</template>

<style lang="scss" scoped>
.module-tabs {
  display: flex;
  gap: 0.25rem;
  border-bottom: 1px solid var(--pico-muted-border-color);

  button {
    margin: 0 0 -1px;
    width: auto;
    padding: 0.5rem 1rem;
    background: transparent;
    border: 0;
    border-bottom: 2px solid transparent;
    border-radius: 0;
    color: var(--pico-muted-color);
    font-size: 0.9rem;

    &:hover { color: inherit; }
    &.active { color: var(--pico-primary); border-bottom-color: var(--pico-primary); }
  }
}
</style>

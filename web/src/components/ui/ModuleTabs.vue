<script setup lang="ts">
import type { ModuleTab } from './moduleTabs.types'
import ModuleTodoButton from '@/modules/Todolist/components/ModuleTodoButton.vue'

// En-tête d'un module (onglets soulignés, bouton To-do à droite) : le même pour tous, pour changer son design en un seul endroit.
defineProps<{
  tabs: ModuleTab[]
  active: string
}>()

const emit = defineEmits<{ (e: 'select', key: string): void }>()
</script>

<template>
  <div class="module-tabs">
    <div class="tabs" role="tablist">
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
    <ModuleTodoButton class="todo" />
  </div>
</template>

<style lang="scss" scoped>
.module-tabs {
  display: flex;
  align-items: center;
  border-bottom: 1px solid var(--pico-muted-border-color);
}

.todo { margin-left: auto; }

// Écran étroit : les onglets défilent, le bouton To-do reste visible.
.tabs {
  display: flex;
  gap: 0.25rem;
  min-width: 0;
  margin-bottom: -1px;
  overflow: auto hidden;
  scrollbar-width: none;

  button {
    flex: none;
    margin: 0;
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

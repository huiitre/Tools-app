<script setup lang="ts">
import type { ModuleTab } from './moduleTabs.types'
import ModuleTodoButton from '@/modules/Todolist/components/ModuleTodoButton.vue'

// En-tête commun aux modules : choix propre au module, onglets, boutons du module, puis bouton To-do.
defineProps<{
  tabs: ModuleTab[]
  active: string
}>()

const emit = defineEmits<{ (e: 'select', key: string): void }>()
</script>

<template>
  <div class="module-tabs">
    <div v-if="$slots.start" class="start"><slot name="start" /></div>
    <div class="tabs" role="tablist">
      <button
        v-for="tab in tabs"
        :key="tab.key"
        type="button"
        role="tab"
        :disabled="tab.disabled"
        :aria-selected="active === tab.key"
        :class="{ active: active === tab.key }"
        @click="emit('select', tab.key)"
      >
        <i v-if="tab.icon" :class="['mdi', tab.icon]" aria-hidden="true" /> {{ tab.label }}
      </button>
    </div>
    <div class="end">
      <slot name="end" />
      <ModuleTodoButton />
    </div>
  </div>
</template>

<style lang="scss" scoped>
.module-tabs {
  display: flex;
  align-items: center;
  min-height: 2.6rem;
  border-bottom: 1px solid var(--pico-muted-border-color);
}

.start { flex: none; padding: 0 0.5rem 0 0.75rem; }

.end {
  display: flex;
  flex: none;
  align-items: center;
  margin-left: auto;
}

// Écran étroit : les onglets défilent, le bouton To-do reste visible.
.tabs {
  display: flex;
  align-self: stretch;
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
// Le choix propre au module passe sur sa propre ligne, au-dessus des onglets.
@media (max-width: 768px) {
  .module-tabs:has(.start) { flex-wrap: wrap; }
  .start { flex-basis: 100%; padding: 0.4rem 0.75rem; }
  .tabs { flex: 1 1 8rem; }
}
</style>

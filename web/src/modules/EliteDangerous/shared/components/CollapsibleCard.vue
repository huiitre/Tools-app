<script setup lang="ts">
import { ref, watch } from 'vue'

// Carte du tableau de bord qui se replie ; son état est retenu d'une session à l'autre.
const props = defineProps<{ title: string; storageKey: string; openByDefault?: boolean }>()
defineSlots<{
  default?: () => unknown
  icon?: () => unknown
  // À droite du titre, visible même repliée.
  actions?: () => unknown
}>()

const saved = localStorage.getItem(props.storageKey)
const open = ref(saved === null ? props.openByDefault : saved === 'true')
watch(open, value => localStorage.setItem(props.storageKey, String(value)))
</script>

<template>
  <section class="collapsible-card" :class="{ closed: !open }">
    <header>
      <h4>
        <button type="button" class="toggle" :aria-expanded="open" @click="open = !open">
          <i class="mdi" :class="open ? 'mdi-chevron-down' : 'mdi-chevron-right'" aria-hidden="true" />
          <slot name="icon" />
          {{ title }}
        </button>
      </h4>
      <slot name="actions" />
    </header>
    <div v-if="open" class="content"><slot /></div>
  </section>
</template>

<style lang="scss" scoped>
// Même carte que les autres blocs du tableau de bord.
.collapsible-card {
  padding: 1rem 1.1rem;
  background: var(--pico-card-background-color);
  border: 1px solid var(--pico-card-border-color);
  border-radius: var(--pico-border-radius);

  // Repliée : une simple ligne, bouton compris.
  &.closed {
    padding-block: 0.45rem;

    // Même hauteur avec ou sans bouton.
    header { min-height: 1.5rem; }
    :slotted(button) { padding-block: 0.05rem; }
  }
}

header {
  display: flex;
  align-items: center;
  gap: 1rem;
}

h4 { flex: 1; min-width: 0; margin: 0; font-size: 0.95rem; }

.toggle {
  display: flex;
  align-items: center;
  gap: 0.4rem;
  width: 100%;
  margin: 0;
  padding: 0;
  color: inherit;
  font: inherit;
  text-align: left;
  background: none;
  border: none;
  box-shadow: none;

  .mdi { color: var(--pico-muted-color); }
}

.content { margin-top: 0.75rem; }
</style>

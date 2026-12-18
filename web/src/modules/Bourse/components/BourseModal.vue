<script setup lang="ts">
import { onBeforeUnmount, onMounted } from 'vue'

// Fenêtre modale du module : fermeture par la croix, Échap ou un clic sur le fond.
const props = defineProps<{ title: string; wide?: boolean; locked?: boolean }>()
const emit = defineEmits<{ (e: 'close'): void }>()

function close() {
  if (!props.locked) emit('close')
}

const onKey = (event: KeyboardEvent) => {
  if (event.key === 'Escape') close()
}

onMounted(() => document.addEventListener('keydown', onKey))
onBeforeUnmount(() => document.removeEventListener('keydown', onKey))
</script>

<template>
  <div class="overlay" @click.self="close">
    <div class="modal" :class="{ wide }" role="dialog" aria-modal="true" :aria-label="title">
      <div class="modal-header">
        <h3>{{ title }}</h3>
        <button type="button" class="close-btn" aria-label="Fermer" @click="close">
          <i class="mdi mdi-close" aria-hidden="true" />
        </button>
      </div>
      <div class="modal-body"><slot /></div>
      <div v-if="$slots.footer" class="modal-footer"><slot name="footer" /></div>
    </div>
  </div>
</template>

<style lang="scss" scoped>
.overlay {
  position: fixed;
  inset: 0;
  background: rgba(0, 0, 0, 0.5);
  display: flex;
  align-items: center;
  justify-content: center;
  z-index: 1000;
  padding: 1rem;
}

.modal {
  background: var(--pico-card-background-color);
  border: 1px solid var(--pico-card-border-color);
  border-radius: var(--pico-border-radius);
  padding: 1.5rem;
  width: 100%;
  max-width: 460px;
  max-height: 90vh;
  overflow-y: auto;
  display: flex;
  flex-direction: column;
  gap: 1.25rem;

  &.wide { max-width: 640px; }
}

.modal-header {
  display: flex;
  align-items: center;
  justify-content: space-between;

  h3 { margin: 0; font-size: 1rem; }
}

.close-btn {
  margin: 0;
  width: auto;
  padding: 0.1rem 0.3rem;
  background: transparent;
  border: 0;
  color: var(--pico-muted-color);
  font-size: 1.2rem;
  &:hover { color: inherit; }
}

.modal-body {
  display: flex;
  flex-direction: column;
  gap: 0.75rem;

  :deep(label) {
    display: flex;
    flex-direction: column;
    gap: 0.25rem;
    font-size: 0.875rem;
    font-weight: 500;

    small { font-weight: 400; color: var(--pico-muted-color); }
  }

  :deep(input), :deep(select) { margin: 0; }
}

.modal-footer {
  display: flex;
  justify-content: flex-end;
  align-items: center;
  gap: 0.75rem;

  :deep(button) { margin: 0; width: auto; }
}
</style>

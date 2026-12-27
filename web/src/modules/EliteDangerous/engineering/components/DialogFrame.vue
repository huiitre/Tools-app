<script setup lang="ts">
import { onBeforeUnmount, onMounted } from 'vue'

// Fenêtre de la page Ingénierie : fermeture par la croix, Échap ou un clic sur le fond.
// fixedHeight : garde sa taille quand le contenu change (recherche, listes qui s'ouvrent).
defineProps<{ label: string; eyebrow: string; title: string; fixedHeight?: boolean }>()
const emit = defineEmits<{ close: [] }>()

const onKey = (event: KeyboardEvent) => { if (event.key === 'Escape') emit('close') }
onMounted(() => window.addEventListener('keydown', onKey))
onBeforeUnmount(() => window.removeEventListener('keydown', onKey))
</script>

<template>
  <Teleport to="body">
    <div class="overlay" @click.self="emit('close')">
      <section class="dialog" :class="{ fixed: fixedHeight }" role="dialog" aria-modal="true" :aria-label="label">
        <header>
          <div class="heading">
            <span class="eyebrow">{{ eyebrow }}</span>
            <h3>{{ title }}</h3>
            <slot name="heading" />
          </div>
          <button type="button" class="icon-button" title="Fermer" @click="emit('close')"><i class="mdi mdi-close" aria-hidden="true" /></button>
        </header>
        <slot />
        <footer v-if="$slots.footer"><slot name="footer" /></footer>
      </section>
    </div>
  </Teleport>
</template>

<style lang="scss" scoped>
@use './engineering.scss';

.overlay {
  position: fixed;
  inset: 0;
  z-index: 1000;
  display: grid;
  place-items: center;
  padding: 1rem;
  background: rgb(0 0 0 / 60%);
}

.dialog {
  display: flex;
  flex-direction: column;
  width: min(860px, 100%);
  max-height: 90vh;
  overflow: hidden;
  font-size: 0.82rem;
  background: var(--pico-card-background-color);
  border: 1px solid var(--pico-muted-border-color);
  border-radius: var(--pico-border-radius);

  &.fixed { height: min(640px, 90vh); }
}

header {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 1rem;
  padding: 0.8rem 1rem;
  border-bottom: 1px solid var(--pico-muted-border-color);
}

.heading { display: flex; flex-direction: column; min-width: 0; line-height: 1.45; }
.eyebrow { color: var(--pico-muted-color); font-size: 0.75rem; }
h3 { margin: 0; font-size: 1rem; font-weight: 600; }

footer {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  padding: 0.6rem 1rem;
  border-top: 1px solid var(--pico-muted-border-color);
}
</style>

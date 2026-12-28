<script setup lang="ts">
import { computed, ref } from 'vue'
import { Dialog, DialogPanel, TransitionChild, TransitionRoot } from '@headlessui/vue'

import BurgerUser from '@/components/Header/BurgerUser.vue'
import BurgerNav from '@/components/Header/BurgerNav.vue'
import { ModuleType } from '@/modules/Auth/auth.store';
import { useDrawerSwipe } from '@/composables/useDrawerSwipe'

const props = defineProps<{
  open: boolean
  // Vrai quand le menu peut s'ouvrir au doigt.
  swipeable: boolean
  modules: Array<ModuleType>
  name: string
  email: string
  avatar?: string
}>()

const emit = defineEmits<{
  (e: 'open'): void
  (e: 'close'): void
  (e: 'logout'): void
}>()

const panel = ref<{ $el: HTMLElement } | null>(null)
const panelElement = computed(() => panel.value?.$el ?? null)

const { dragging, panelStyle, overlayStyle } = useDrawerSwipe({
  side: 'left',
  isOpen: () => props.open,
  panel: () => panelElement.value,
  canOpen: () => props.swipeable,
  open: () => emit('open'),
  close: () => emit('close')
})
</script>

<template>
  <TransitionRoot :show="open || dragging" as="template">
    <Dialog class="burger-root" :initial-focus="panelElement" @close="emit('close')">
      <!-- Overlay -->
      <TransitionChild
        as="template"
        enter="overlay-enter"
        enter-from="overlay-enter-from"
        enter-to="overlay-enter-to"
        leave="overlay-leave"
        leave-from="overlay-leave-from"
        leave-to="overlay-leave-to"
      >
        <div class="burger-overlay" :style="overlayStyle" />
      </TransitionChild>

      <!-- Panel -->
      <TransitionChild
        as="template"
        enter="panel-enter"
        enter-from="panel-enter-from"
        enter-to="panel-enter-to"
        leave="panel-leave"
        leave-from="panel-leave-from"
        leave-to="panel-leave-to"
      >
        <DialogPanel ref="panel" class="burger-panel" tabindex="-1" :style="panelStyle">
          <!-- USER -->
          <BurgerUser
            :name="name"
            :email="email"
            :avatar="avatar"
          />

          <hr />

          <!-- NAV + MODULES -->
          <BurgerNav
            :modules="modules"
            @close="emit('close')"
            @logout="emit('logout')"
          />
        </DialogPanel>
      </TransitionChild>
    </Dialog>
  </TransitionRoot>
</template>

<style scoped>
/* ===== Root / overlay ===== */
.burger-root {
  position: fixed;
  inset: 0;
  z-index: 1100;
}

.burger-overlay {
  position: fixed;
  inset: 0;
  background: rgba(0, 0, 0, 0.4);
  transition: opacity 200ms ease-out;
}

/* ===== Panel ===== */
.burger-panel {
  position: fixed;
  top: 56px;
  left: 0;

  width: 85vw;
  height: 100dvh;
  padding-top: calc(var(--header-height, 0));
  padding-left: 1rem;
  padding-right: 1rem;

  background: var(--pico-background-color);
  color: var(--pico-color);
  outline: none;

  display: flex;
  flex-direction: column;
  gap: 1rem;

  /* Fin de course quand le doigt lâche le menu. */
  transition: transform 200ms ease-out;
  will-change: transform;
}

/* Desktop */
@media (min-width: 640px) {
  .burger-panel {
    width: 280px;
  }
}

/* ===== Panel slide ===== */
.panel-enter {
  transition: transform 300ms ease-out;
}
.panel-enter-from {
  transform: translateX(-100%);
}
.panel-enter-to {
  transform: translateX(0);
}

.panel-leave {
  transition: transform 200ms ease-in;
}
.panel-leave-from {
  transform: translateX(0);
}
.panel-leave-to {
  transform: translateX(-100%);
}

/* ===== Overlay fade ===== */
.overlay-enter {
  transition: opacity 200ms ease-out;
}
.overlay-enter-from {
  opacity: 0;
}
.overlay-enter-to {
  opacity: 1;
}

.overlay-leave {
  transition: opacity 150ms ease-in;
}
.overlay-leave-from {
  opacity: 1;
}
.overlay-leave-to {
  opacity: 0;
}
</style>

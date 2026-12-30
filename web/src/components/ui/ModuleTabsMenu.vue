<script setup lang="ts">
import { onBeforeUnmount, onMounted, ref, toRef } from 'vue'
import { useFloating, offset, flip, shift, autoUpdate } from '@floating-ui/vue'
import type { ModuleTab } from './moduleTabs.types'

// Onglets qui ne tiennent pas dans la barre d'un module.
const props = defineProps<{ tabs: ModuleTab[]; active: string; opener: HTMLElement | null }>()
const emit = defineEmits<{ (e: 'select', key: string): void; (e: 'close'): void }>()

const menu = ref<HTMLElement | null>(null)

const { floatingStyles } = useFloating(toRef(props, 'opener'), menu, {
  placement: 'bottom-start',
  middleware: [offset(4), flip(), shift({ padding: 8 })],
  whileElementsMounted: autoUpdate,
})

const isInside = (target: EventTarget | null) =>
  !!menu.value?.contains(target as Node) || !!props.opener?.contains(target as Node)

function onOutside(event: Event) {
  if (!isInside(event.target)) emit('close')
}

function onKeydown(event: KeyboardEvent) {
  if (event.key !== 'Escape') return
  props.opener?.focus()
  emit('close')
}

// Le menu est hors de l'en-tête dans la page : le clavier y entre à l'ouverture, et en sortir le ferme.
function onFocusOut(event: FocusEvent) {
  if (event.relatedTarget && !isInside(event.relatedTarget)) emit('close')
}

onMounted(() => {
  menu.value?.querySelector<HTMLElement>('button:not(:disabled)')?.focus({ preventScroll: true })
  window.addEventListener('mousedown', onOutside)
  window.addEventListener('scroll', onOutside, { capture: true })
  window.addEventListener('keydown', onKeydown)
})

onBeforeUnmount(() => {
  window.removeEventListener('mousedown', onOutside)
  window.removeEventListener('scroll', onOutside, { capture: true })
  window.removeEventListener('keydown', onKeydown)
})
</script>

<template>
  <Teleport to="body">
    <div ref="menu" class="module-tabs-menu" :style="floatingStyles" @focusout="onFocusOut">
      <button
        v-for="tab in tabs"
        :key="tab.key"
        type="button"
        :disabled="tab.disabled"
        :aria-current="active === tab.key ? 'page' : undefined"
        :class="{ active: active === tab.key }"
        @click="emit('select', tab.key)"
      >
        <i v-if="tab.icon" :class="['mdi', tab.icon]" aria-hidden="true" /> {{ tab.label }}
      </button>
    </div>
  </Teleport>
</template>

<style lang="scss" scoped>
.module-tabs-menu {
  position: absolute;
  z-index: 1000;
  display: flex;
  flex-direction: column;
  min-width: 12rem;
  max-height: calc(100vh - 130px);
  padding: 0.35rem;
  overflow-y: auto;
  background: var(--pico-card-background-color);
  border: 1px solid var(--pico-card-border-color);
  border-radius: var(--pico-border-radius);
  box-shadow: 0 8px 24px rgb(0 0 0 / 25%);

  button {
    margin: 0;
    width: 100%;
    padding: 0.5rem 0.75rem;
    background: transparent;
    border: 0;
    color: var(--pico-muted-color);
    font-size: 0.9rem;
    text-align: left;
    white-space: nowrap;

    &:hover { color: var(--pico-primary); }
    &.active { color: var(--pico-primary); }
  }
}
</style>

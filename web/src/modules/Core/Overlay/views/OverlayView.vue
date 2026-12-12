<script setup lang="ts">
import { computed, defineAsyncComponent, onBeforeUnmount, onMounted, ref, shallowRef, type Component } from 'vue'
import OverlayFrame from '../components/OverlayFrame.vue'
import { overlayComponents } from '../overlay.registry'
import type { OverlayState } from '../types/overlay.types'

// Fenêtre d'un overlay : le cadre, le composant du module dans le slot, la taille et le déplacement.

const state = ref<OverlayState | null>(null)
const content = shallowRef<Component | null>(null)
const root = ref<HTMLElement | null>(null)
const locked = ref(false)
let resizeObserver: ResizeObserver | null = null

const props = computed(() => state.value?.props ?? {})

function applyState(next: OverlayState | null) {
  const previous = state.value?.component
  state.value = next
  if (!next || next.component === previous) return
  const loader = overlayComponents[next.component]
  content.value = loader ? defineAsyncComponent(loader) : null
}

// Toute la carte se déplace à la souris, sauf ce qui se clique.
function onMouseDown(event: MouseEvent) {
  if (event.button !== 0 || locked.value) return
  const target = event.target as HTMLElement
  if (target.closest('button, a, input, select, textarea, label')) return
  window.overlay?.dragStart()
}

function onMouseUp() {
  window.overlay?.dragStop()
}

function toggleLock() {
  locked.value = !locked.value
  window.overlay?.setLocked(locked.value)
}

function closeOverlay() {
  window.overlay?.close()
}

function fitWindow() {
  if (!root.value) return
  const rect = root.value.getBoundingClientRect()
  window.overlay?.resize(rect.width, rect.height)
}

onMounted(async () => {
  // La fenêtre est transparente : rien du thème de l'application ne doit peindre le fond.
  for (const element of [document.documentElement, document.body]) {
    element.style.background = 'transparent'
    element.style.overflow = 'hidden'
    element.style.margin = '0'
  }

  window.overlay?.onState(applyState)
  window.addEventListener('mouseup', onMouseUp)
  applyState(await window.overlay?.getState() ?? null)
  locked.value = await window.overlay?.getLocked() ?? false

  resizeObserver = new ResizeObserver(fitWindow)
  if (root.value) resizeObserver.observe(root.value)
})

onBeforeUnmount(() => {
  resizeObserver?.disconnect()
  window.removeEventListener('mouseup', onMouseUp)
})
</script>

<template>
  <div ref="root" class="overlay-root" :class="{ locked }" @mousedown="onMouseDown">
    <OverlayFrame
      v-if="state"
      :title="state.title"
      :closable="state.closable"
      :lockable="state.lockable"
      :locked="locked"
      :border-color="state.borderColor"
      @close="closeOverlay"
      @toggle-lock="toggleLock"
    >
      <component :is="content" v-if="content" v-bind="props" />
      <span v-else class="missing">Composant inconnu : {{ state.component }}</span>
    </OverlayFrame>
  </div>
</template>

<style lang="scss" scoped>
.overlay-root {
  display: inline-block;
  cursor: move;

  &.locked { cursor: default; }
}

.missing { color: #e57373; }
</style>

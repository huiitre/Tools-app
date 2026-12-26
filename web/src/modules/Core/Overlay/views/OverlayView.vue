<script setup lang="ts">
import { computed, defineAsyncComponent, nextTick, onBeforeUnmount, onMounted, ref, shallowRef, type Component } from 'vue'
import OverlayFrame from '../components/OverlayFrame.vue'
import { overlayComponents } from '../overlay.registry'
import type { OverlayLayout, OverlayState } from '../types/overlay.types'

// Fenêtre d'un overlay : le cadre, le composant du module dans le slot, la taille et le déplacement.

const state = ref<OverlayState | null>(null)
const content = shallowRef<Component | null>(null)
const root = ref<HTMLElement | null>(null)
const locked = ref(false)
// Taille choisie à la main (coin bas-droit) : la fenêtre ne suit plus le contenu, qui défile.
const sized = ref(false)
// Collé à un autre overlay : largeur et hauteur maximale imposées.
const layout = ref<OverlayLayout | null>(null)
let resizing = false
let resizeObserver: ResizeObserver | null = null

const props = computed(() => state.value?.props ?? {})
const rootWidth = computed(() => layout.value?.width ? `${layout.value.width}px` : undefined)
const maxHeight = computed(() => layout.value ? `${layout.value.maxHeight}px` : undefined)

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
  // Clic sur une barre de défilement : on fait défiler, on ne déplace pas.
  if (target.scrollHeight > target.clientHeight && event.offsetX >= target.clientWidth) return
  // Sans sélection de texte : la glisser ensuite ferait perdre le relâchement de la souris.
  event.preventDefault()
  window.overlay?.dragStart()
}

function onMouseUp() {
  if (resizing) {
    resizing = false
    window.overlay?.resizeStop()
    return
  }
  window.overlay?.dragStop()
}

function startResize() {
  if (locked.value || !state.value?.resizable) return
  resizing = true
  sized.value = true
  window.overlay?.resizeStart()
}

// Double-clic sur le coin : la fenêtre reprend la taille de son contenu.
async function resetSize() {
  if (locked.value) return
  sized.value = false
  window.overlay?.resetSize()
  await nextTick()
  fitWindow()
}

function toggleLock() {
  locked.value = !locked.value
  window.overlay?.setLocked(locked.value)
}

function closeOverlay() {
  window.overlay?.close()
}

function showTools() {
  window.overlay?.showTools()
}

function fitWindow() {
  if (!root.value || sized.value) return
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
  window.overlay?.onLayout((next) => { layout.value = next })
  window.addEventListener('mouseup', onMouseUp)
  applyState(await window.overlay?.getState() ?? null)
  layout.value = await window.overlay?.getLayout() ?? null
  locked.value = await window.overlay?.getLocked() ?? false
  sized.value = await window.overlay?.isSized() ?? false

  resizeObserver = new ResizeObserver(fitWindow)
  if (root.value) resizeObserver.observe(root.value)
})

onBeforeUnmount(() => {
  resizeObserver?.disconnect()
  window.removeEventListener('mouseup', onMouseUp)
})
</script>

<template>
  <div ref="root" class="overlay-root" :class="{ locked, sized }" :style="{ width: rootWidth }" @mousedown="onMouseDown">
    <OverlayFrame
      v-if="state"
      :title="state.title"
      :closable="state.closable"
      :lockable="state.lockable"
      :locked="locked"
      :filled="sized"
      :max-height="maxHeight"
      :border-color="state.borderColor"
      :title-color="state.titleColor"
      @close="closeOverlay"
      @toggle-lock="toggleLock"
      @show-tools="showTools"
    >
      <component :is="content" v-if="content" v-bind="props" />
      <span v-else class="missing">Composant inconnu : {{ state.component }}</span>
    </OverlayFrame>
    <span
      v-if="state?.resizable && !locked"
      class="resize-handle"
      title="Glisser pour redimensionner, double-clic pour revenir à la taille du contenu"
      @mousedown.stop.prevent="startResize"
      @dblclick.stop="resetSize"
    />
  </div>
</template>

<style lang="scss" scoped>
.overlay-root {
  position: relative;
  display: inline-block;
  cursor: move;

  &.locked { cursor: default; }

  &.sized {
    display: block;
    width: 100vw;
    height: 100vh;
  }
}

.resize-handle {
  position: absolute;
  right: 0;
  bottom: 0;
  width: 14px;
  height: 14px;
  cursor: nwse-resize;
  // Deux traits en diagonale, discrets sur le fond sombre.
  background: linear-gradient(135deg, transparent 50%, rgba(255, 255, 255, 0.45) 50%, rgba(255, 255, 255, 0.45) 60%, transparent 60%, transparent 75%, rgba(255, 255, 255, 0.45) 75%, rgba(255, 255, 255, 0.45) 85%, transparent 85%);
  border-bottom-right-radius: 6px;
}

.missing { color: #e57373; }
</style>

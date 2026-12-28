<script setup lang="ts">
import { nextTick, onBeforeUnmount, ref, watch } from 'vue'
import { useDrawerSwipe } from '@/composables/useDrawerSwipe'

const WIDTH_KEY = 'todolist.module.width'
const KEYBOARD_STEP_PX = 24

const props = defineProps<{
  open: boolean
  title: string
  // Boutons d'ouverture : ils ferment eux-mêmes le panneau, ce n'est pas un clic à l'extérieur.
  openers: Array<HTMLElement | null>
}>()

const emit = defineEmits<{ open: []; close: [] }>()

const panel = ref<HTMLElement | null>(null)

// Largeur choisie, la même pour tous les panneaux To-do ; sans choix, celle du style. Les limites sont dans le style.
const width = ref(Number(localStorage.getItem(WIDTH_KEY)) || null)
const resizing = ref(false)

// Quitter le champ en cours enregistre la saisie, avant que le panneau ne disparaisse.
function close() {
  const focused = document.activeElement
  if (focused instanceof HTMLElement && panel.value?.contains(focused)) focused.blur()
  emit('close')
}

const { dragging, panelStyle } = useDrawerSwipe({
  side: 'right',
  isOpen: () => props.open,
  panel: () => panel.value,
  canOpen: () => true,
  open: () => emit('open'),
  close
})

function startResize(event: PointerEvent) {
  const handle = event.currentTarget as HTMLElement
  handle.setPointerCapture(event.pointerId)
  resizing.value = true
}

function resize(event: PointerEvent) {
  if (!resizing.value || !panel.value) return
  width.value = Math.round(panel.value.getBoundingClientRect().right - event.clientX)
}

function stopResize() {
  if (!resizing.value) return
  resizing.value = false
  saveWidth()
}

async function resizeBy(delta: number) {
  if (!panel.value) return
  width.value = panel.value.offsetWidth + delta
  await saveWidth()
}

// La largeur affichée, une fois les limites appliquées.
async function saveWidth() {
  await nextTick()
  if (!panel.value) return
  width.value = panel.value.offsetWidth
  localStorage.setItem(WIDTH_KEY, String(width.value))
}

function onMouseDown(event: MouseEvent) {
  const path = event.composedPath()
  if (panel.value && path.includes(panel.value)) return
  if (props.openers.some(opener => opener && path.includes(opener))) return
  close()
}

// Dans un champ de modification, Échap annule la saisie : le panneau ne se ferme qu'au suivant.
function onKeyDown(event: KeyboardEvent) {
  if (event.key !== 'Escape') return
  if (event.target instanceof Element && event.target.matches('textarea, .name-input, .title-input')) return
  close()
}

function stopListening() {
  document.removeEventListener('mousedown', onMouseDown, true)
  document.removeEventListener('keydown', onKeyDown, true)
}

watch(() => props.open, async open => {
  if (!open) return stopListening()
  document.addEventListener('mousedown', onMouseDown, true)
  document.addEventListener('keydown', onKeyDown, true)
  await nextTick()
  panel.value?.focus()
}, { immediate: true })

onBeforeUnmount(stopListening)
</script>

<template>
  <Teleport to="body">
    <Transition name="slide">
      <aside
        v-if="open || dragging"
        ref="panel"
        class="side-panel"
        :style="[panelStyle, width ? { '--panel-width': `${width}px` } : {}]"
        role="dialog"
        :aria-label="title"
        tabindex="-1"
      >
        <div
          class="resizer"
          :class="{ active: resizing }"
          role="separator"
          aria-orientation="vertical"
          aria-label="Largeur du panneau"
          title="Tirer pour changer la largeur"
          tabindex="0"
          @pointerdown.left="startResize"
          @pointermove="resize"
          @lostpointercapture="stopResize"
          @keydown.left.prevent="resizeBy(KEYBOARD_STEP_PX)"
          @keydown.right.prevent="resizeBy(-KEYBOARD_STEP_PX)"
        />

        <div class="side-panel-body">
          <header class="side-panel-header">
            <strong>{{ title }}</strong>
            <button type="button" class="close" aria-label="Fermer" title="Fermer" @click="close">
              <i class="mdi mdi-close" aria-hidden="true" />
            </button>
          </header>

          <slot />
        </div>
      </aside>
    </Transition>
  </Teleport>
</template>

<style lang="scss" scoped>
// Sous l'en-tête de Tools (56 px), au-dessus de la page.
.side-panel {
  position: fixed;
  top: 56px;
  right: 0;
  bottom: 0;
  z-index: 990;
  width: clamp(24rem, var(--panel-width, 34rem), 90vw);
  background: var(--pico-background-color);
  border-left: 1px solid var(--pico-muted-border-color);
  box-shadow: -8px 0 24px rgb(0 0 0 / 25%);
  outline: none;
  // Fin de course quand le doigt lâche le panneau.
  transition: transform 0.2s ease;

  // Tablette : le panneau peut prendre tout l'écran.
  @media (max-width: 1024px) { width: clamp(24rem, var(--panel-width, 34rem), 100vw); }
  // Téléphone : toujours tout l'écran.
  @media (max-width: 768px) { width: 100vw; }
}

.side-panel-body {
  height: 100%;
  padding: 0.9rem 1.1rem;
  display: flex;
  flex-direction: column;
  gap: 0.9rem;
  overflow-y: auto;

  // Hauteur naturelle : une longue liste défile avec le panneau, au lieu d'être écrasée et de déborder.
  > * { flex: none; }
}

// Bord gauche à tirer, un peu plus large que le trait pour s'attraper facilement.
.resizer {
  position: absolute;
  top: 0;
  bottom: 0;
  left: -4px;
  z-index: 1;
  width: 8px;
  cursor: col-resize;
  touch-action: none;
  user-select: none;
  outline: none;

  &:hover, &:focus-visible, &.active { background: color-mix(in srgb, var(--pico-primary) 55%, transparent); }

  @media (max-width: 768px) { display: none; }
}

.side-panel-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  font-size: 0.9rem;
  color: var(--pico-muted-color);
}

.close {
  margin: 0;
  width: 2rem;
  height: 2rem;
  padding: 0;
  border: 0;
  background: transparent;
  color: var(--pico-muted-color);
  font-size: 1.15rem;

  &:hover { color: inherit; }
}

.slide-enter-active, .slide-leave-active { transition: transform 0.2s ease; }
.slide-enter-from, .slide-leave-to { transform: translateX(100%); }

@media (prefers-reduced-motion: reduce) {
  .side-panel, .slide-enter-active, .slide-leave-active { transition: none; }
}
</style>

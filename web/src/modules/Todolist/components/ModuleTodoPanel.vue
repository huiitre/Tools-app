<script setup lang="ts">
import { computed, nextTick, onBeforeUnmount, ref, watch } from 'vue'
import { useAuthStore } from '@/modules/Auth/auth.store'
import toast from '@/services/toast'
import { useTodolistStore } from '../todolist.store'
import { nextListColor } from '../utils/todolist.utils'
import TodolistPanel from './TodolistPanel.vue'

const WIDTH_KEY = 'todolist.module.width'
const KEYBOARD_STEP_PX = 24

const props = defineProps<{
  open: boolean
  moduleCode: string
  // Bouton d'ouverture : il ferme lui-même le panneau, ce n'est pas un clic à l'extérieur.
  opener: HTMLElement | null
}>()

const emit = defineEmits<{ close: [] }>()

const store = useTodolistStore()
const auth = useAuthStore()

const panel = ref<HTMLElement | null>(null)
const newName = ref('')
const creating = ref(false)

const storageKey = `todolist.module.${props.moduleCode}`
const openedId = ref(Number(localStorage.getItem(storageKey)) || null)

// Largeur choisie, la même pour tous les modules ; sans choix, celle du style. Les limites sont dans le style.
const width = ref(Number(localStorage.getItem(WIDTH_KEY)) || null)
const resizing = ref(false)

const moduleName = computed(() => auth.user?.modules.find(module => module.code === props.moduleCode)?.name ?? props.moduleCode)
const lists = computed(() => store.listsOf(props.moduleCode))
// Dernière liste ouverte dans ce module, sinon la première.
const selected = computed(() => lists.value.find(list => list.id === openedId.value) ?? lists.value[0] ?? null)

function select(todolistId: number) {
  openedId.value = todolistId
  localStorage.setItem(storageKey, String(todolistId))
}

async function create() {
  const name = newName.value.trim()
  if (!name) return
  creating.value = true
  try {
    const created = await store.createList(name, nextListColor(store.todolists), false, props.moduleCode)
    if (created) select(created.id)
    newName.value = ''
  } catch (error: any) {
    toast.error(error?.response?.data?.message || 'Impossible de créer la liste.')
  } finally {
    creating.value = false
  }
}

// Quitter le champ en cours enregistre la saisie, avant que le panneau ne disparaisse.
function close() {
  const focused = document.activeElement
  if (focused instanceof HTMLElement && panel.value?.contains(focused)) focused.blur()
  emit('close')
}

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
  if (props.opener && path.includes(props.opener)) return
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
        v-if="open"
        ref="panel"
        class="module-todo"
        :style="width ? { '--panel-width': `${width}px` } : undefined"
        role="dialog"
        :aria-label="`To-do ${moduleName}`"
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

        <div class="module-todo-body">
          <header class="module-todo-header">
            <strong>To-do · {{ moduleName }}</strong>
            <button type="button" class="close" aria-label="Fermer" title="Fermer" @click="close">
              <i class="mdi mdi-close" aria-hidden="true" />
            </button>
          </header>

          <p v-if="store.error" class="message">
            {{ store.error }}
            <button type="button" class="retry" @click="store.reload()">Réessayer</button>
          </p>
          <p v-else-if="!store.loaded" class="message" aria-busy="true">Chargement de vos listes…</p>

          <template v-else>
            <form class="create" @submit.prevent="create">
              <input v-model="newName" type="text" maxlength="255" placeholder="Ajouter une liste à ce module…" aria-label="Ajouter une liste" :disabled="creating">
              <button type="submit" title="Ajouter la liste" aria-label="Ajouter la liste" :disabled="creating || !newName.trim()">
                <i class="mdi mdi-plus" aria-hidden="true" />
              </button>
            </form>

            <div v-if="lists.length > 1" class="lists">
              <button
                v-for="list in lists"
                :key="list.id"
                type="button"
                class="list"
                :class="{ active: list.id === selected?.id }"
                :aria-pressed="list.id === selected?.id"
                @click="select(list.id)"
              >
                <span class="dot" :style="{ background: list.colorHex }" />
                {{ list.name }}
                <span v-if="store.remainingOf(list.id)" class="remaining">{{ store.remainingOf(list.id) }}</span>
              </button>
            </div>

            <TodolistPanel v-if="selected" :key="selected.id" :todolist="selected" hide-module />
            <p v-else class="message">
              Aucune liste liée à ce module. Ajoutez-en une ci-dessus, ou liez une liste existante depuis la
              <RouterLink to="/todolist">page To-do</RouterLink>.
            </p>
          </template>
        </div>
      </aside>
    </Transition>
  </Teleport>
</template>

<style lang="scss" scoped>
// Sous l'en-tête de Tools (56 px), au-dessus de la page.
.module-todo {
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

  // Tablette : le panneau peut prendre tout l'écran.
  @media (max-width: 1024px) { width: clamp(24rem, var(--panel-width, 34rem), 100vw); }
  // Téléphone : toujours tout l'écran.
  @media (max-width: 768px) { width: 100vw; }
}

.module-todo-body {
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

.module-todo-header {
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

.message {
  margin: 0;
  padding: 1rem 0;
  color: var(--pico-muted-color);
  font-size: 0.85rem;
}

.retry {
  margin: 0 0 0 0.5rem;
  width: auto;
  padding: 0.2rem 0.6rem;
  font-size: 0.75rem;
}

.lists {
  display: flex;
  flex-wrap: wrap;
  gap: 0.35rem;
}

.list {
  margin: 0;
  width: auto;
  max-width: 100%;
  padding: 0.3rem 0.7rem;
  display: inline-flex;
  align-items: center;
  gap: 0.45rem;
  border: 1px solid var(--pico-card-border-color);
  border-radius: 8px;
  background: transparent;
  color: inherit;
  font-size: 0.8rem;
  text-align: left;

  &:hover, &.active { border-color: var(--pico-primary); }
  &.active { font-weight: 600; }
}

.dot {
  flex: none;
  width: 0.6rem;
  height: 0.6rem;
  border-radius: 50%;
}

.remaining { color: var(--pico-muted-color); font-size: 0.72rem; }

.create {
  display: flex;
  gap: 0.4rem;
  margin: 0;

  input {
    margin: 0;
    height: 2.1rem;
    padding: 0 0.6rem;
    font-size: 0.8rem;
  }

  button {
    flex: none;
    margin: 0;
    width: 2.1rem;
    height: 2.1rem;
    padding: 0;
    background: transparent;
    border-color: var(--pico-card-border-color);
    color: var(--pico-primary);
  }
}

.slide-enter-active, .slide-leave-active { transition: transform 0.2s ease; }
.slide-enter-from, .slide-leave-to { transform: translateX(100%); }

@media (prefers-reduced-motion: reduce) {
  .slide-enter-active, .slide-leave-active { transition: none; }
}
</style>

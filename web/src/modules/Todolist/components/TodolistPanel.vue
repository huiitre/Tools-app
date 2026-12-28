<script setup lang="ts">
import { computed, nextTick, ref, watch } from 'vue'
import { useRouter } from 'vue-router'
import { VueDraggable } from 'vue-draggable-plus'
import { useTodolistStore } from '../todolist.store'
import TodoItem from './TodoItem.vue'
import type { Todo, TodoFilter, TodoPatch, TodoSort, Todolist } from '../types/todolist.types'
import { linkableModules, PRIORITY_LABELS, parseQuickAdd, progress, reorderedTodos, visibleTodos } from '../utils/todolist.utils'
import toast from '@/services/toast'
import { useAuthStore } from '@/modules/Auth/auth.store'
import { errorMessage } from '@/services/errorMessage'

const SORT_KEY = 'todolist.sort'

const props = defineProps<{
  todolist: Todolist
  // Dans le panneau d'un module, le lien est déjà connu : le choix du module est masqué.
  hideModule?: boolean
}>()

const store = useTodolistStore()
const auth = useAuthStore()
const router = useRouter()

// Seuls les modules qui ont une page peuvent montrer la liste.
const modules = computed(() => linkableModules(auth.user?.modules ?? []).filter(module => router.hasRoute(module.code)))
// Lien gardé vers un module qui n'est plus ouvert à l'utilisateur.
const closedModule = computed(() => {
  const code = props.todolist.moduleCode
  return code && !modules.value.some(module => module.code === code) ? code : null
})

const filter = ref<TodoFilter>('open')
const sort = ref<TodoSort>((localStorage.getItem(SORT_KEY) as TodoSort) || 'manual')
const search = ref('')
const quickAdd = ref('')
const adding = ref(false)
const quickAddInput = ref<HTMLInputElement | null>(null)

const renaming = ref(false)
const draftName = ref('')
const nameInput = ref<HTMLInputElement | null>(null)
const confirmingDelete = ref(false)

watch(sort, value => localStorage.setItem(SORT_KEY, value))

// Changer de liste repart d'un état neutre : pas de recherche ni d'édition héritée de la précédente.
watch(() => props.todolist.id, () => {
  search.value = ''
  renaming.value = false
  confirmingDelete.value = false
})

const todos = computed(() => store.todosOf(props.todolist.id))
const stats = computed(() => progress(todos.value))
const openCount = computed(() => stats.value.total - stats.value.done)
const visible = computed(() => visibleTodos(todos.value, filter.value, sort.value, search.value))
const openVisible = computed(() => visible.value.filter(todo => !todo.completed))
const doneVisible = computed(() => visible.value.filter(todo => todo.completed))
const quickPreview = computed(() => parseQuickAdd(quickAdd.value))

// Le glisser-déposer n'a de sens que sur l'ordre manuel complet des tâches ouvertes.
const canDrag = computed(() => sort.value === 'manual' && !search.value.trim() && filter.value !== 'done')

const draggableOpen = ref<Todo[]>([])
watch(openVisible, value => { draggableOpen.value = [...value] }, { immediate: true })

async function add() {
  const { name, priority } = quickPreview.value
  if (!name) return
  adding.value = true
  try {
    await store.addTodo(props.todolist.id, name, priority)
    quickAdd.value = ''
    if (filter.value === 'done') filter.value = 'open'
  } catch (error) {
    toast.error(errorMessage(error, "Impossible d'ajouter la tâche."))
  } finally {
    adding.value = false
    await nextTick()
    quickAddInput.value?.focus()
  }
}

async function updateTodo(todo: Todo, patch: TodoPatch) {
  try {
    await store.updateTodo(props.todolist.id, todo.id, patch)
  } catch (error) {
    toast.error(errorMessage(error, 'Impossible de modifier la tâche.'))
  }
}

async function removeTodo(todo: Todo) {
  try {
    await store.removeTodo(props.todolist.id, todo.id)
  } catch (error) {
    toast.error(errorMessage(error, 'Impossible de supprimer la tâche.'))
  }
}

async function persistOrder() {
  try {
    await store.applyTodoOrder(props.todolist.id, reorderedTodos(todos.value, draggableOpen.value.map(todo => todo.id)))
  } catch (error) {
    draggableOpen.value = [...openVisible.value]
    toast.error(errorMessage(error, "Impossible d'enregistrer le nouvel ordre."))
  }
}

async function clearCompleted() {
  const done = stats.value.done
  const question = done > 1 ? `Supprimer définitivement les ${done} tâches terminées ?` : 'Supprimer définitivement la tâche terminée ?'
  if (!confirm(question)) return
  try {
    const count = await store.clearCompleted(props.todolist.id)
    toast.success(`${count} tâche${count > 1 ? 's' : ''} terminée${count > 1 ? 's' : ''} supprimée${count > 1 ? 's' : ''}.`)
  } catch (error) {
    toast.error(errorMessage(error, 'Impossible de supprimer les tâches terminées.'))
  }
}

async function updateList(patch: Partial<Todolist>, fallback: string) {
  try {
    await store.updateList(props.todolist.id, patch)
  } catch (error) {
    toast.error(errorMessage(error, fallback))
  }
}

async function startRename() {
  draftName.value = props.todolist.name
  renaming.value = true
  await nextTick()
  nameInput.value?.select()
}

function confirmRename() {
  const name = draftName.value.trim()
  renaming.value = false
  if (name && name !== props.todolist.name) updateList({ name }, 'Impossible de renommer la liste.')
}

function changeColor(event: Event) {
  const colorHex = (event.target as HTMLInputElement).value.toUpperCase()
  if (colorHex !== props.todolist.colorHex.toUpperCase()) updateList({ colorHex }, 'Impossible de changer la couleur.')
}

function changeModule(event: Event) {
  updateList({ moduleCode: (event.target as HTMLSelectElement).value || null }, 'Impossible de lier la liste au module.')
}

async function toggleArchived() {
  try {
    await store.setArchived(props.todolist.id, props.todolist.active)
    toast.success(props.todolist.active ? 'Liste restaurée.' : 'Liste archivée.')
  } catch (error) {
    toast.error(errorMessage(error, "Impossible d'archiver la liste."))
  }
}

async function removeList() {
  try {
    await store.removeList(props.todolist.id)
    toast.success('Liste supprimée.')
  } catch (error) {
    toast.error(errorMessage(error, 'Impossible de supprimer la liste.'))
  } finally {
    confirmingDelete.value = false
  }
}
</script>

<template>
  <section class="panel" :style="{ '--list-color': todolist.colorHex }">
    <header class="panel-header">
      <!-- Pastille cliquable : le sélecteur natif est posé dessus, invisible. -->
      <label class="swatch" title="Changer la couleur">
        <input type="color" :value="todolist.colorHex" @change="changeColor">
      </label>

      <input
        v-if="renaming"
        ref="nameInput"
        v-model="draftName"
        type="text"
        maxlength="255"
        class="title-input"
        @keyup.enter="confirmRename"
        @keyup.escape="renaming = false"
        @blur="confirmRename"
      >
      <h2 v-else class="title" title="Renommer" @click="startRename">{{ todolist.name }}</h2>

      <span v-if="!todolist.active" class="archived-badge">Archivée</span>

      <div class="header-actions">
        <select
          v-if="!hideModule"
          class="module-select"
          aria-label="Module lié"
          title="La liste s'ouvre aussi depuis l'en-tête de ce module"
          :value="todolist.moduleCode ?? ''"
          @change="changeModule"
        >
          <option value="">Aucun module</option>
          <option v-if="closedModule" :value="closedModule" disabled>{{ closedModule }} (accès fermé)</option>
          <option v-for="module in modules" :key="module.id" :value="module.code">{{ module.name }}</option>
        </select>

        <button
          v-if="todolist.active"
          type="button"
          class="icon-btn"
          :class="{ starred: todolist.favorite }"
          :title="todolist.favorite ? 'Retirer des favorites' : 'Ajouter aux favorites'"
          @click="updateList({ favorite: !todolist.favorite }, 'Impossible de modifier la liste.')"
        >
          <i class="mdi" :class="todolist.favorite ? 'mdi-star' : 'mdi-star-outline'" />
        </button>

        <button
          type="button"
          class="icon-btn"
          :title="todolist.active ? 'Archiver la liste' : 'Restaurer la liste'"
          @click="toggleArchived"
        >
          <i class="mdi" :class="todolist.active ? 'mdi-archive-arrow-down-outline' : 'mdi-archive-arrow-up-outline'" />
        </button>

        <button
          v-if="!confirmingDelete"
          type="button"
          class="icon-btn danger"
          title="Supprimer la liste"
          @click="confirmingDelete = true"
        >
          <i class="mdi mdi-trash-can-outline" />
        </button>
        <span v-else class="confirm-delete">
          Supprimer la liste et ses {{ stats.total }} tâche{{ stats.total > 1 ? 's' : '' }} ?
          <button type="button" class="icon-btn danger" title="Confirmer" @click="removeList">
            <i class="mdi mdi-check" />
          </button>
          <button type="button" class="icon-btn" title="Annuler" @click="confirmingDelete = false">
            <i class="mdi mdi-close" />
          </button>
        </span>
      </div>
    </header>

    <div v-if="stats.total" class="progress">
      <div class="progress-bar"><span :style="{ width: `${stats.percent}%` }" /></div>
      <span class="progress-label">
        <strong>{{ stats.done }}</strong> / {{ stats.total }} terminée{{ stats.done > 1 ? 's' : '' }}
      </span>
    </div>

    <form class="quick-add" @submit.prevent="add">
      <i class="mdi mdi-plus quick-add-icon" />
      <input
        ref="quickAddInput"
        v-model="quickAdd"
        type="text"
        maxlength="257"
        placeholder="Ajouter une tâche…"
        :disabled="adding"
      >
      <span
        v-if="quickPreview.priority"
        class="quick-priority"
        :class="`priority-${quickPreview.priority.toLowerCase()}`"
      >
        {{ PRIORITY_LABELS[quickPreview.priority] }}
      </span>
      <kbd v-if="quickPreview.name" class="enter-hint">Entrée</kbd>
      <!-- Visible seulement en saisie, mais sa place reste réservée (voir le style). -->
      <p class="quick-help">Commencez par <code>!</code> pour une priorité haute, <code>!!</code> pour urgente.</p>
    </form>

    <div class="toolbar">
      <div class="segmented" role="tablist">
        <button type="button" :class="{ selected: filter === 'open' }" @click="filter = 'open'">
          À faire <span class="count">{{ openCount }}</span>
        </button>
        <button type="button" :class="{ selected: filter === 'done' }" @click="filter = 'done'">
          Terminées <span class="count">{{ stats.done }}</span>
        </button>
        <button type="button" :class="{ selected: filter === 'all' }" @click="filter = 'all'">
          Toutes <span class="count">{{ stats.total }}</span>
        </button>
      </div>

      <div class="search">
        <i class="mdi mdi-magnify" />
        <!-- type="text" : Pico ajoute sa propre loupe aux champs de recherche. -->
        <input v-model="search" type="text" inputmode="search" placeholder="Rechercher">
      </div>

      <button
        type="button"
        class="tool-btn"
        :title="sort === 'manual' ? 'Trier par priorité' : 'Revenir à l\'ordre manuel'"
        @click="sort = sort === 'manual' ? 'priority' : 'manual'"
      >
        <i class="mdi" :class="sort === 'manual' ? 'mdi-format-list-numbered' : 'mdi-sort-variant'" />
        {{ sort === 'manual' ? 'Ordre manuel' : 'Par priorité' }}
      </button>

      <button
        v-if="stats.done"
        type="button"
        class="tool-btn danger"
        title="Supprimer toutes les tâches terminées"
        @click="clearCompleted"
      >
        <i class="mdi mdi-broom" />
        Nettoyer
      </button>
    </div>

    <div class="todos">
      <VueDraggable
        v-if="draggableOpen.length"
        v-model="draggableOpen"
        tag="ul"
        class="todo-list"
        handle=".drag-handle"
        :animation="150"
        :disabled="!canDrag"
        @end="persistOrder"
      >
        <TodoItem
          v-for="todo in draggableOpen"
          :key="todo.id"
          :todo="todo"
          :draggable="canDrag"
          @update="patch => updateTodo(todo, patch)"
          @remove="removeTodo(todo)"
        />
      </VueDraggable>

      <template v-if="doneVisible.length">
        <p v-if="filter === 'all' && draggableOpen.length" class="group-title">Terminées</p>
        <ul class="todo-list">
          <TodoItem
            v-for="todo in doneVisible"
            :key="todo.id"
            :todo="todo"
            :draggable="false"
            @update="patch => updateTodo(todo, patch)"
            @remove="removeTodo(todo)"
          />
        </ul>
      </template>

      <div v-if="!visible.length" class="empty">
        <template v-if="search.trim()">
          <i class="mdi mdi-text-search" />
          <p>Aucune tâche ne correspond à « {{ search.trim() }} ».</p>
        </template>
        <template v-else-if="!stats.total">
          <i class="mdi mdi-clipboard-text-outline" />
          <p>Liste vide. Ajoutez une première tâche ci-dessus.</p>
        </template>
        <template v-else-if="filter === 'open'">
          <i class="mdi mdi-party-popper" />
          <p>Tout est fait. Bien joué.</p>
        </template>
        <template v-else>
          <i class="mdi mdi-progress-check" />
          <p>Aucune tâche terminée pour l'instant.</p>
        </template>
      </div>
    </div>
  </section>
</template>

<style lang="scss" scoped>
.panel {
  display: flex;
  flex-direction: column;
  gap: 0.9rem;
  min-width: 0;
  min-height: 0;
}

/* ── En-tête ─────────────────────────────────────────────────────── */
.panel-header {
  display: flex;
  align-items: center;
  gap: 0.7rem;
  min-height: 2.4rem;
}

.swatch {
  position: relative;
  flex: none;
  width: 1.1rem;
  height: 1.1rem;
  margin: 0;
  border-radius: 50%;
  background: var(--list-color);
  box-shadow: 0 0 0 3px color-mix(in srgb, var(--list-color) 25%, transparent);
  cursor: pointer;

  input {
    position: absolute;
    inset: 0;
    width: 100%;
    height: 100%;
    margin: 0;
    padding: 0;
    opacity: 0;
    cursor: pointer;
  }
}

.title {
  margin: 0;
  font-size: 1.35rem;
  font-weight: 700;
  line-height: 1.2;
  cursor: text;
  overflow-wrap: anywhere;
}

.title-input {
  margin: 0;
  height: 2.3rem;
  font-size: 1.15rem;
  font-weight: 600;
  max-width: 28rem;
}

.archived-badge {
  font-size: 0.7rem;
  padding: 0.1rem 0.5rem;
  border-radius: 999px;
  border: 1px solid var(--pico-muted-border-color);
  color: var(--pico-muted-color);
}

.header-actions {
  margin-left: auto;
  display: flex;
  align-items: center;
  gap: 0.2rem;
}

.module-select {
  margin: 0;
  width: auto;
  max-width: 11rem;
  height: 2rem;
  padding: 0 1.9rem 0 0.6rem;
  font-size: 0.78rem;
}

.confirm-delete {
  display: inline-flex;
  align-items: center;
  gap: 0.2rem;
  font-size: 0.78rem;
  color: #e5484d;
  margin-left: 0.3rem;
}

.icon-btn {
  margin: 0;
  width: 2rem;
  height: 2rem;
  padding: 0;
  border: none;
  border-radius: 8px;
  background: transparent;
  color: var(--pico-muted-color);
  display: inline-flex;
  align-items: center;
  justify-content: center;
  font-size: 1.15rem;
  cursor: pointer;

  &:hover { background: color-mix(in srgb, var(--pico-muted-border-color) 45%, transparent); color: inherit; }
  &.danger:hover { color: #e5484d; }
  &.starred { color: #f5b301; }
}

// Écran étroit : le module et les actions passent sous le nom, qui garde toute la largeur.
@media (max-width: 768px) {
  .panel-header { flex-wrap: wrap; }
  .title, .title-input { flex: 1; }
  .header-actions { flex-basis: 100%; }
  .module-select { margin-right: auto; }
}

/* ── Progression ─────────────────────────────────────────────────── */
.progress {
  display: flex;
  align-items: center;
  gap: 0.75rem;
}

.progress-bar {
  flex: 1;
  height: 6px;
  border-radius: 999px;
  background: color-mix(in srgb, var(--pico-muted-border-color) 60%, transparent);
  overflow: hidden;

  span {
    display: block;
    height: 100%;
    border-radius: inherit;
    background: var(--list-color);
    transition: width 0.3s ease;
  }
}

.progress-label {
  font-size: 0.75rem;
  color: var(--pico-muted-color);
  white-space: nowrap;

  strong { color: var(--pico-color); }
}

/* ── Ajout rapide ────────────────────────────────────────────────── */
.quick-add {
  position: relative;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  margin: 0;

  // Place toujours réservée : la faire apparaître déplaçait la page au moment du clic suivant.
  &:focus-within .quick-help { visibility: visible; opacity: 1; }

  input {
    margin: 0;
    height: 2.6rem;
    padding-left: 2.2rem;
    padding-right: 8rem;
    font-size: 0.9rem;
    border-radius: 10px;
  }
}

.quick-help {
  visibility: hidden;
  opacity: 0;
  transition: opacity 0.15s;
  width: 100%;
  margin: 0.35rem 0 0 0.25rem;
  font-size: 0.72rem;
  color: var(--pico-muted-color);

  code { font-size: 0.7rem; padding: 0 0.3rem; }
}

.quick-add-icon {
  position: absolute;
  top: 1.3rem;
  transform: translateY(-50%);
  left: 0.75rem;
  font-size: 1.15rem;
  color: var(--pico-primary);
  pointer-events: none;
}

.quick-priority,
.enter-hint {
  position: absolute;
  top: 1.3rem;
  transform: translateY(-50%);
  pointer-events: none;
  font-size: 0.68rem;
}

.quick-priority {
  right: 4.4rem;
  font-weight: 600;
  padding: 0.1rem 0.5rem;
  border-radius: 999px;

  &.priority-haut { background: color-mix(in srgb, #dd8a2d 18%, transparent); color: #dd8a2d; }
  &.priority-urgent { background: color-mix(in srgb, #e5484d 18%, transparent); color: #e5484d; }
}

.enter-hint {
  right: 0.75rem;
  padding: 0.1rem 0.4rem;
  color: var(--pico-muted-color);
  background: transparent;
  border: 1px solid var(--pico-muted-border-color);
}

/* ── Barre d'outils ──────────────────────────────────────────────── */
.toolbar {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  flex-wrap: wrap;
}

.segmented {
  display: inline-flex;
  padding: 2px;
  border-radius: 8px;
  border: 1px solid var(--pico-card-border-color);

  button {
    margin: 0;
    width: auto;
    height: 1.8rem;
    padding: 0 0.7rem;
    border: none;
    border-radius: 6px;
    background: transparent;
    color: var(--pico-muted-color);
    font-size: 0.75rem;
    display: inline-flex;
    align-items: center;
    gap: 0.35rem;
    cursor: pointer;

    &:hover { color: inherit; }

    &.selected {
      background: color-mix(in srgb, var(--pico-primary) 16%, transparent);
      color: inherit;
      font-weight: 600;
    }
  }

  .count {
    font-size: 0.68rem;
    color: var(--pico-muted-color);
    font-weight: 500;
  }
}

.search {
  position: relative;
  display: flex;
  align-items: center;
  flex: 1;
  min-width: 9rem;
  max-width: 16rem;

  i {
    position: absolute;
    left: 0.55rem;
    color: var(--pico-muted-color);
    pointer-events: none;
  }

  input {
    margin: 0;
    height: 2rem;
    padding: 0 0.6rem 0 1.9rem;
    font-size: 0.78rem;
  }
}

.tool-btn {
  margin: 0;
  width: auto;
  height: 2rem;
  padding: 0 0.7rem;
  font-size: 0.75rem;
  display: inline-flex;
  align-items: center;
  gap: 0.35rem;
  white-space: nowrap;
  background: transparent;
  border: 1px solid var(--pico-card-border-color);
  color: inherit;

  &:hover { border-color: var(--pico-primary); background: transparent; }
  &.danger:hover { border-color: #e5484d; color: #e5484d; }
}

/* ── Tâches ──────────────────────────────────────────────────────── */
.todos {
  display: flex;
  flex-direction: column;
  gap: 0.4rem;
  padding-bottom: 1rem;
}

.todo-list {
  margin: 0;
  padding: 0;
  display: flex;
  flex-direction: column;
  gap: 0.4rem;
}

.group-title {
  margin: 0.8rem 0 0.1rem;
  font-size: 0.68rem;
  font-weight: 600;
  text-transform: uppercase;
  letter-spacing: 0.06em;
  color: var(--pico-muted-color);
}

.empty {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 0.4rem;
  padding: 3rem 0;
  color: var(--pico-muted-color);
  text-align: center;

  i { font-size: 2.2rem; opacity: 0.6; }
  p { margin: 0; font-size: 0.85rem; }
}
</style>

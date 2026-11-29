<script setup lang="ts">
import { computed, nextTick, ref } from 'vue'
import type { Todo, TodoPatch } from '../types/todolist.types'
import { PRIORITY_LABELS, nextPriority } from '../utils/todolist.utils'
import MarkdownContent from '@/components/ui/MarkdownContent.vue'
import MarkdownEditor from '@/components/ui/MarkdownEditor.vue'

const props = defineProps<{
  todo: Todo
  draggable: boolean
}>()

const emit = defineEmits<{
  update: [patch: TodoPatch]
  remove: []
}>()

const editingName = ref(false)
const draftName = ref('')
const nameInput = ref<HTMLInputElement | null>(null)

const expanded = ref(false)
const draftDescription = ref('')
const descriptionEditor = ref<InstanceType<typeof MarkdownEditor> | null>(null)

const hasDescription = computed(() => !!props.todo.description?.trim())

async function startEditName() {
  draftName.value = props.todo.name
  editingName.value = true
  await nextTick()
  nameInput.value?.select()
}

function confirmName() {
  const name = draftName.value.trim()
  editingName.value = false
  if (name && name !== props.todo.name) emit('update', { name })
}

async function toggleDescription() {
  if (expanded.value) return closeDescription()
  draftDescription.value = props.todo.description ?? ''
  expanded.value = true
  await nextTick()
  descriptionEditor.value?.focus()
}

// Échap abandonne la saisie.
function cancelDescription() {
  draftDescription.value = props.todo.description ?? ''
  expanded.value = false
}

// Quitter le champ enregistre et referme. Une chaîne vide efface la description : l'API ne
// laisse inchangé qu'un champ absent.
function closeDescription() {
  if (!expanded.value) return
  expanded.value = false
  const description = draftDescription.value.trim()
  if (description !== (props.todo.description ?? '').trim()) emit('update', { description })
}
</script>

<template>
  <li class="todo" :class="[`priority-${todo.priority.toLowerCase()}`, { completed: todo.completed, expanded }]">
    <div class="todo-row">
      <span v-if="draggable" class="drag-handle" title="Glisser pour réordonner">
        <i class="mdi mdi-drag-vertical" />
      </span>

      <!-- Case carrée, comme partout dans l'application. -->
      <button
        type="button"
        class="check"
        :class="{ checked: todo.completed }"
        :title="todo.completed ? 'Marquer à faire' : 'Marquer terminée'"
        @click="emit('update', { completed: !todo.completed })"
      >
        <i v-if="todo.completed" class="mdi mdi-check-bold" />
      </button>

      <input
        v-if="editingName"
        ref="nameInput"
        v-model="draftName"
        type="text"
        maxlength="255"
        class="name-input"
        @keyup.enter="confirmName"
        @keyup.escape="editingName = false"
        @blur="confirmName"
      >
      <span v-else class="name" title="Modifier" @click="startEditName">{{ todo.name }}</span>

      <button
        type="button"
        class="icon-btn description-btn"
        :class="{ present: hasDescription, open: expanded }"
        :title="hasDescription ? 'Voir la description' : 'Ajouter une description'"
        @mousedown.prevent
        @click="toggleDescription"
      >
        <i class="mdi" :class="hasDescription ? 'mdi-text-box-outline' : 'mdi-text-box-plus-outline'" />
      </button>

      <button
        type="button"
        class="priority"
        :title="`Priorité ${PRIORITY_LABELS[todo.priority].toLowerCase()} — cliquer pour changer`"
        @click="emit('update', { priority: nextPriority(todo.priority) })"
      >
        {{ PRIORITY_LABELS[todo.priority] }}
      </button>

      <button type="button" class="icon-btn danger remove-btn" title="Supprimer la tâche" @click="emit('remove')">
        <i class="mdi mdi-trash-can-outline" />
      </button>
    </div>

    <!-- Liens et cases sont gérés par MarkdownContent ; un clic ailleurs ouvre l'édition. -->
    <MarkdownContent
      v-if="hasDescription && !expanded"
      class="description-preview"
      :source="todo.description ?? ''"
      @toggle-task="description => emit('update', { description })"
      @click="toggleDescription"
    />

    <div v-if="expanded" class="description-editor">
      <MarkdownEditor
        ref="descriptionEditor"
        v-model="draftDescription"
        placeholder="Détails, liens, notes… Markdown accepté."
        @blur="closeDescription"
        @cancel="cancelDescription"
        @submit="closeDescription"
      />
      <span class="hint">Enregistré en quittant le champ ou avec Ctrl+Entrée · Échap pour annuler</span>
    </div>
  </li>
</template>

<style lang="scss" scoped>
.todo {
  --priority-color: var(--pico-muted-border-color);
  list-style: none;
  margin: 0;
  padding: 0.45rem 0.6rem 0.45rem 0.5rem;
  border-radius: 8px;
  border: 1px solid var(--pico-card-border-color);
  border-left: 3px solid var(--priority-color);
  background: var(--pico-card-background-color);
  transition: border-color 0.15s, background-color 0.15s, opacity 0.15s;

  &:hover {
    border-color: var(--pico-muted-border-color);
    border-left-color: var(--priority-color);

    .remove-btn,
    .description-btn { opacity: 1; }
  }

  &.priority-haut { --priority-color: #dd8a2d; }
  &.priority-urgent { --priority-color: #e5484d; }

  &.completed {
    opacity: 0.6;
    border-left-color: var(--pico-muted-border-color);

    .name { text-decoration: line-through; color: var(--pico-muted-color); }
    .priority { display: none; }
  }
}

.todo-row {
  display: flex;
  align-items: center;
  gap: 0.55rem;
  min-height: 1.9rem;
}

.drag-handle {
  cursor: grab;
  color: var(--pico-muted-color);
  display: inline-flex;
  margin: 0 -0.3rem 0 -0.1rem;
  opacity: 0.5;

  &:hover { opacity: 1; }
}

.check {
  flex: none;
  width: 1.15rem;
  height: 1.15rem;
  margin: 0;
  padding: 0;
  border-radius: 4px;
  border: 2px solid var(--pico-muted-border-color);
  background: transparent;
  color: inherit;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  font-size: 0.75rem;
  cursor: pointer;

  &:hover { border-color: var(--pico-primary); }

  &.checked {
    background: var(--pico-primary-background);
    border-color: var(--pico-primary-background);
    color: var(--pico-primary-inverse);
  }
}

.name {
  flex: 1;
  min-width: 0;
  font-size: 0.875rem;
  line-height: 1.35;
  cursor: text;
  overflow-wrap: anywhere;
}

.name-input {
  flex: 1;
  margin: 0;
  height: 1.9rem;
  padding: 0 0.5rem;
  font-size: 0.875rem;
}

.priority {
  flex: none;
  margin: 0;
  width: auto;
  height: 1.35rem;
  padding: 0 0.5rem;
  border-radius: 999px;
  font-size: 0.68rem;
  font-weight: 600;
  letter-spacing: 0.02em;
  border: 1px solid color-mix(in srgb, var(--priority-color) 55%, transparent);
  background: color-mix(in srgb, var(--priority-color) 14%, transparent);
  color: inherit;
  cursor: pointer;

  .priority-normal & {
    color: var(--pico-muted-color);
    background: transparent;
    border-color: var(--pico-muted-border-color);
  }
}

.icon-btn {
  flex: none;
  margin: 0;
  width: 1.75rem;
  height: 1.75rem;
  padding: 0;
  border: none;
  border-radius: 6px;
  background: transparent;
  color: var(--pico-muted-color);
  display: inline-flex;
  align-items: center;
  justify-content: center;
  font-size: 1rem;
  cursor: pointer;

  &:hover { background: color-mix(in srgb, var(--pico-muted-border-color) 45%, transparent); color: inherit; }
  &.danger:hover { color: #e5484d; }
}

// Discrets jusqu'au survol de la ligne ; une description existante reste toujours visible.
.remove-btn,
.description-btn { opacity: 0; }

.description-btn.present,
.description-btn.open { opacity: 1; color: var(--pico-primary); }

@media (hover: none) {
  .remove-btn,
  .description-btn { opacity: 1; }
}

.description-preview {
  margin: 0.25rem 0 0 1.7rem;
  font-size: 0.8rem;
  color: var(--pico-muted-color);
  cursor: pointer;
}

.description-editor {
  margin: 0.4rem 0 0 1.7rem;
  display: flex;
  flex-direction: column;
  gap: 0.25rem;

  .hint { font-size: 0.68rem; color: var(--pico-muted-color); }
}
</style>

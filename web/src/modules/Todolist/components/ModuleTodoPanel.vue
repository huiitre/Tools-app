<script setup lang="ts">
import { computed, ref } from 'vue'
import { useAuthStore } from '@/modules/Auth/auth.store'
import { useTodolistStore } from '../todolist.store'
import TodolistCreateForm from './TodolistCreateForm.vue'
import TodolistPanel from './TodolistPanel.vue'
import TodoSidePanel from './TodoSidePanel.vue'

const props = defineProps<{
  open: boolean
  moduleCode: string
  opener: HTMLElement | null
}>()

const emit = defineEmits<{ open: []; close: [] }>()

const store = useTodolistStore()
const auth = useAuthStore()

const storageKey = `todolist.module.${props.moduleCode}`
const openedId = ref(Number(localStorage.getItem(storageKey)) || null)

const moduleName = computed(() => auth.user?.modules.find(module => module.code === props.moduleCode)?.name ?? props.moduleCode)
const lists = computed(() => store.listsOf(props.moduleCode))
// Dernière liste ouverte dans ce module, sinon la première.
const selected = computed(() => lists.value.find(list => list.id === openedId.value) ?? lists.value[0] ?? null)

function select(todolistId: number) {
  openedId.value = todolistId
  localStorage.setItem(storageKey, String(todolistId))
}
</script>

<template>
  <TodoSidePanel :open="open" :title="`To-do · ${moduleName}`" :openers="[opener]" @open="emit('open')" @close="emit('close')">
    <p v-if="store.error" class="message">
      {{ store.error }}
      <button type="button" class="retry" @click="store.reload()">Réessayer</button>
    </p>
    <p v-else-if="!store.loaded" class="message" aria-busy="true">Chargement de vos listes…</p>

    <template v-else>
      <TodolistCreateForm placeholder="Ajouter une liste à ce module…" :module-code="moduleCode" @created="select" />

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
  </TodoSidePanel>
</template>

<style lang="scss" scoped>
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
</style>

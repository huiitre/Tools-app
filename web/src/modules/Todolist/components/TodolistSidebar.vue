<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { VueDraggable } from 'vue-draggable-plus'
import { useTodolistStore } from '../todolist.store'
import { useAuthStore } from '@/modules/Auth/auth.store'
import { groupByModule, groupTodolists } from '../utils/todolist.utils'
import type { TodolistModuleGroup } from '../utils/todolist.utils'
import toast from '@/services/toast'
import TodolistCreateForm from './TodolistCreateForm.vue'
import { useScreen } from '@/composables/useScreen'

// Une liste vient d'être choisie ou créée.
const emit = defineEmits<{ opened: [] }>()

const store = useTodolistStore()
const auth = useAuthStore()
const { isCompact } = useScreen()

// Au doigt, une liste ne se déplace qu'après un appui long : un glissement simple fait défiler.
const LONG_PRESS_MS = 400

const showArchived = ref(false)

const archived = computed(() => groupTodolists(store.todolists).archived)

// Copies locales pour le glisser-déposer : l'ordre n'est appliqué au store qu'au lâcher.
const moduleGroups = ref<TodolistModuleGroup[]>([])
function resetGroups() {
  moduleGroups.value = groupByModule(store.todolists, auth.user?.modules ?? [])
}
watch(() => [store.todolists, auth.user?.modules], resetGroups, { immediate: true, deep: true })

function reason(error: any, fallback: string) {
  return error?.response?.data?.message || error?.message || fallback
}

function open(todolistId: number) {
  store.select(todolistId)
  emit('opened')
}

async function persistOrder() {
  try {
    await store.reorderLists([...moduleGroups.value.flatMap(group => group.lists), ...archived.value].map(list => list.id))
  } catch (error) {
    toast.error(reason(error, "Impossible d'enregistrer le nouvel ordre."))
  } finally {
    // Une favorite reste en tête de son module, même déposée plus bas.
    resetGroups()
  }
}
</script>

<template>
  <aside class="sidebar">
    <TodolistCreateForm placeholder="Nouvelle liste…" @created="open" />

    <!-- Pas de <nav> : Pico y met ses listes en ligne (flex, marges négatives). -->
    <div class="lists">
      <template v-for="group in moduleGroups" :key="group.moduleCode ?? ''">
        <p class="section-title">{{ group.name }}</p>
        <VueDraggable
          v-model="group.lists"
          tag="ul"
          :animation="150"
          :delay="LONG_PRESS_MS"
          :delay-on-touch-only="true"
          :touch-start-threshold="5"
          :force-fallback="isCompact"
          @end="persistOrder"
        >
          <li v-for="list in group.lists" :key="list.id">
            <button
              type="button"
              class="list-entry"
              :class="{ active: list.id === store.selectedId }"
              @click="open(list.id)"
            >
              <span class="dot" :style="{ background: list.colorHex }" />
              <span class="list-name">{{ list.name }}</span>
              <i v-if="list.favorite" class="mdi mdi-star" title="Favorite" />
              <span v-if="store.remainingOf(list.id)" class="remaining">{{ store.remainingOf(list.id) }}</span>
            </button>
          </li>
        </VueDraggable>
      </template>

      <template v-if="archived.length">
        <button type="button" class="section-toggle" @click="showArchived = !showArchived">
          <i class="mdi" :class="showArchived ? 'mdi-chevron-down' : 'mdi-chevron-right'" />
          Archivées
          <span class="archived-count">{{ archived.length }}</span>
        </button>
        <ul v-if="showArchived">
          <li v-for="list in archived" :key="list.id">
            <button
              type="button"
              class="list-entry archived"
              :class="{ active: list.id === store.selectedId }"
              @click="open(list.id)"
            >
              <span class="dot" :style="{ background: list.colorHex }" />
              <span class="list-name">{{ list.name }}</span>
            </button>
          </li>
        </ul>
      </template>
    </div>
  </aside>
</template>

<style lang="scss" scoped>
.sidebar {
  display: flex;
  flex-direction: column;
  gap: 0.75rem;
  min-height: 0;
}

.lists {
  display: flex;
  flex-direction: column;
  gap: 0.15rem;

  ul { margin: 0; padding: 0; display: flex; flex-direction: column; gap: 0.15rem; }
  li { list-style: none; margin: 0; }
}

.section-title {
  margin: 0.6rem 0 0.2rem;
  padding: 0 0.5rem;
  font-size: 0.68rem;
  font-weight: 600;
  text-transform: uppercase;
  letter-spacing: 0.06em;
  color: var(--pico-muted-color);
}

.mdi-star { flex: none; color: #f5b301; font-size: 0.8rem; }

.list-entry {
  width: 100%;
  margin: 0;
  padding: 0.45rem 0.6rem;
  border: none;
  border-radius: 8px;
  background: transparent;
  color: inherit;
  display: flex;
  align-items: center;
  gap: 0.6rem;
  font-size: 0.85rem;
  text-align: left;
  cursor: pointer;

  &:hover { background: color-mix(in srgb, var(--pico-muted-border-color) 35%, transparent); }

  &.active {
    background: color-mix(in srgb, var(--pico-primary) 14%, transparent);
    font-weight: 600;
  }

  &.archived { color: var(--pico-muted-color); }
}

.dot {
  flex: none;
  width: 0.65rem;
  height: 0.65rem;
  border-radius: 50%;
}

.list-name {
  flex: 1;
  min-width: 0;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.remaining {
  flex: none;
  font-size: 0.7rem;
  font-weight: 600;
  min-width: 1.3rem;
  padding: 0.05rem 0.4rem;
  border-radius: 999px;
  text-align: center;
  background: color-mix(in srgb, var(--pico-muted-border-color) 55%, transparent);
  color: var(--pico-muted-color);
}

.section-toggle {
  margin: 0.6rem 0 0.1rem;
  width: 100%;
  padding: 0.3rem 0.5rem;
  border: none;
  background: transparent;
  color: var(--pico-muted-color);
  display: flex;
  align-items: center;
  gap: 0.3rem;
  font-size: 0.72rem;
  font-weight: 600;
  text-transform: uppercase;
  letter-spacing: 0.06em;
  cursor: pointer;

  &:hover { color: inherit; }
}

.archived-count { margin-left: auto; font-weight: 500; }

@media (pointer: coarse) {
  .list-entry { padding: 0.65rem 0.6rem; user-select: none; -webkit-touch-callout: none; }

  // Fin de l'appui long : la liste est prise, elle peut être déplacée.
  .sortable-chosen .list-entry { background: var(--pico-card-background-color); box-shadow: 0 0 0 2px var(--pico-primary); }
}
</style>

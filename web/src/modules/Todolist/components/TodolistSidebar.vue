<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { VueDraggable } from 'vue-draggable-plus'
import { useTodolistStore } from '../todolist.store'
import { groupTodolists } from '../utils/todolist.utils'
import type { Todolist } from '../types/todolist.types'
import toast from '@/services/toast'

// Couleurs proposées à la création ; la couleur se change ensuite librement dans l'en-tête.
const PALETTE = ['#3B82F6', '#22C55E', '#F59E0B', '#EF4444', '#A855F7', '#14B8A6', '#EC4899', '#64748B']

const store = useTodolistStore()

const newName = ref('')
const creating = ref(false)
const showArchived = ref(false)

const groups = computed(() => groupTodolists(store.todolists))

// Copies locales pour le glisser-déposer : l'ordre n'est appliqué au store qu'au lâcher.
const favorites = ref<Todolist[]>([])
const others = ref<Todolist[]>([])
watch(groups, value => {
  favorites.value = [...value.favorites]
  others.value = [...value.others]
}, { immediate: true })

function reason(error: any, fallback: string) {
  return error?.response?.data?.message || error?.message || fallback
}

async function create() {
  const name = newName.value.trim()
  if (!name) return
  creating.value = true
  try {
    await store.createList(name, PALETTE[store.todolists.length % PALETTE.length])
    newName.value = ''
  } catch (error) {
    toast.error(reason(error, 'Impossible de créer la liste.'))
  } finally {
    creating.value = false
  }
}

async function persistOrder() {
  try {
    await store.reorderLists([...favorites.value, ...others.value, ...groups.value.archived].map(list => list.id))
  } catch (error) {
    toast.error(reason(error, "Impossible d'enregistrer le nouvel ordre."))
  }
}
</script>

<template>
  <aside class="sidebar">
    <form class="create" @submit.prevent="create">
      <input
        v-model="newName"
        type="text"
        maxlength="255"
        placeholder="Nouvelle liste…"
        :disabled="creating"
      >
      <button type="submit" class="create-btn" title="Créer la liste" :disabled="creating || !newName.trim()">
        <i class="mdi mdi-plus" />
      </button>
    </form>

    <!-- Pas de <nav> : Pico y met ses listes en ligne (flex, marges négatives). -->
    <div class="lists">
      <template v-if="favorites.length">
        <p class="section-title"><i class="mdi mdi-star" /> Favorites</p>
        <VueDraggable v-model="favorites" tag="ul" :animation="150" @end="persistOrder">
          <li v-for="list in favorites" :key="list.id">
            <button
              type="button"
              class="list-entry"
              :class="{ active: list.id === store.selectedId }"
              @click="store.select(list.id)"
            >
              <span class="dot" :style="{ background: list.colorHex }" />
              <span class="list-name">{{ list.name }}</span>
              <span v-if="store.remainingOf(list.id)" class="remaining">{{ store.remainingOf(list.id) }}</span>
            </button>
          </li>
        </VueDraggable>
      </template>

      <p v-if="favorites.length && others.length" class="section-title">Listes</p>
      <VueDraggable v-model="others" tag="ul" :animation="150" @end="persistOrder">
        <li v-for="list in others" :key="list.id">
          <button
            type="button"
            class="list-entry"
            :class="{ active: list.id === store.selectedId }"
            @click="store.select(list.id)"
          >
            <span class="dot" :style="{ background: list.colorHex }" />
            <span class="list-name">{{ list.name }}</span>
            <span v-if="store.remainingOf(list.id)" class="remaining">{{ store.remainingOf(list.id) }}</span>
          </button>
        </li>
      </VueDraggable>

      <template v-if="groups.archived.length">
        <button type="button" class="section-toggle" @click="showArchived = !showArchived">
          <i class="mdi" :class="showArchived ? 'mdi-chevron-down' : 'mdi-chevron-right'" />
          Archivées
          <span class="archived-count">{{ groups.archived.length }}</span>
        </button>
        <ul v-if="showArchived">
          <li v-for="list in groups.archived" :key="list.id">
            <button
              type="button"
              class="list-entry archived"
              :class="{ active: list.id === store.selectedId }"
              @click="store.select(list.id)"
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

.create {
  display: flex;
  gap: 0.4rem;
  margin: 0;

  input {
    margin: 0;
    height: 2.1rem;
    font-size: 0.8rem;
    padding: 0 0.6rem;
  }
}

.create-btn {
  flex: none;
  margin: 0;
  width: 2.1rem;
  height: 2.1rem;
  padding: 0;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  font-size: 1.1rem;
  background: transparent;
  border-color: var(--pico-card-border-color);
  color: var(--pico-primary);

  &:hover:not(:disabled) { border-color: var(--pico-primary); background: transparent; }
}

.lists {
  overflow-y: auto;
  min-height: 0;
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

  .mdi-star { color: #f5b301; }
}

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

// Mobile : les listes deviennent une rangée de pastilles qui défile, les tâches restent en haut d'écran.
@media (max-width: 768px) {
  .lists {
    flex-direction: row;
    align-items: center;
    overflow-x: auto;
    overflow-y: hidden;
    gap: 0.4rem;
    padding-bottom: 0.25rem;

    ul { flex-direction: row; gap: 0.4rem; }
  }

  .section-title { display: none; }

  .list-entry {
    width: auto;
    white-space: nowrap;
    border: 1px solid var(--pico-card-border-color);
    border-radius: 999px;
    padding: 0.35rem 0.75rem;
  }

  .list-name { overflow: visible; }

  .section-toggle {
    width: auto;
    margin: 0;
    white-space: nowrap;
  }
}
</style>

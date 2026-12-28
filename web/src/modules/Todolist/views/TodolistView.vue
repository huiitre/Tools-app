<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import ModuleLayout from '@/components/ui/ModuleLayout.vue'
import ModuleTabs from '@/components/ui/ModuleTabs.vue'
import { useScreen } from '@/composables/useScreen'
import { useTodolistStore } from '../todolist.store'
import TodolistSidebar from '../components/TodolistSidebar.vue'
import TodolistPanel from '../components/TodolistPanel.vue'
import TodoSidePanel from '../components/TodoSidePanel.vue'
import TodoHeaderButton from '../components/TodoHeaderButton.vue'

const store = useTodolistStore()
const { isCompact } = useScreen()

const listsOpen = ref(false)
const listsButton = ref<HTMLButtonElement | null>(null)
const headerButton = ref<InstanceType<typeof TodoHeaderButton> | null>(null)
const listsOpeners = computed(() => [listsButton.value, headerButton.value?.element ?? null])

onMounted(() => store.ensureLoaded())
</script>

<template>
  <ModuleLayout>
    <template #header>
      <ModuleTabs :tabs="[]" active="">
        <template #end>
          <!-- Sur PC, la colonne des listes est déjà affichée. -->
          <TodoHeaderButton v-if="isCompact && store.loaded && !store.error" ref="headerButton" :open="listsOpen" label="Mes listes" @toggle="listsOpen = !listsOpen" />
        </template>
      </ModuleTabs>
    </template>

    <div class="todolist-page">
      <div v-if="store.error" class="error-banner">
        <i class="mdi mdi-alert-circle-outline" />
        {{ store.error }}
        <button type="button" class="retry" @click="store.reload()">Réessayer</button>
      </div>

      <div v-else-if="store.loading && !store.loaded" class="status">
        <span class="spinner" />
        Chargement de vos listes…
      </div>

      <div v-else class="layout" :class="{ compact: isCompact }">
        <template v-if="isCompact">
          <button ref="listsButton" type="button" class="lists-button" :aria-expanded="listsOpen" @click="listsOpen = !listsOpen">
            <i class="mdi mdi-format-list-bulleted" aria-hidden="true" />
            Mes listes
          </button>
          <TodoSidePanel :open="listsOpen" title="Mes listes" :openers="listsOpeners" @open="listsOpen = true" @close="listsOpen = false">
            <TodolistSidebar @opened="listsOpen = false" />
          </TodoSidePanel>
        </template>
        <TodolistSidebar v-else class="layout-sidebar" />

        <TodolistPanel v-if="store.selected" :todolist="store.selected" class="layout-panel" />

        <div v-else class="layout-panel welcome">
          <i class="mdi mdi-format-list-checks" />
          <h2>{{ store.todolists.length ? 'Choisissez une liste' : 'Créez votre première liste' }}</h2>
          <p>Courses, travail, projets… une liste par sujet.</p>
        </div>
      </div>
    </div>
  </ModuleLayout>
</template>

<style lang="scss" scoped>
// Pas de défilement interne : c'est la page qui défile, liste et tâches comprises.
.layout {
  display: grid;
  align-items: start;
  grid-template-columns: 240px minmax(0, 1fr);
  gap: 2rem;

  // minmax(0, …) : sans lui, une tâche longue impose sa largeur et la page déborde.
  &.compact { grid-template-columns: minmax(0, 1fr); gap: 1rem; }
}

.layout-sidebar {
  min-width: 0;
  border-right: 1px solid var(--pico-muted-border-color);
  padding-right: 1.25rem;
}

.welcome {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: 0.4rem;
  color: var(--pico-muted-color);
  text-align: center;

  i { font-size: 3rem; color: var(--pico-primary); opacity: 0.7; }
  h2 { margin: 0; font-size: 1.15rem; color: var(--pico-color); }
  p { margin: 0; font-size: 0.85rem; }
}

.lists-button {
  justify-self: start;
  display: inline-flex;
  align-items: center;
  gap: 0.45rem;
  margin: 0;
  width: auto;
  padding: 0.4rem 0.8rem;
  border: 1px solid var(--pico-card-border-color);
  border-radius: 8px;
  background: transparent;
  color: inherit;
  font-size: 0.85rem;
}

.status {
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 0.75rem;
  padding: 3rem 0;
  color: var(--pico-muted-color);
  font-size: 0.9rem;
}

.spinner {
  width: 20px;
  height: 20px;
  border: 2px solid var(--pico-card-border-color);
  border-top-color: var(--pico-primary);
  border-radius: 50%;
  animation: spin 0.8s linear infinite;
}

@keyframes spin {
  to { transform: rotate(360deg); }
}

.error-banner {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  padding: 0.75rem 1rem;
  border-radius: 8px;
  background: color-mix(in srgb, #e53e3e 10%, transparent);
  border: 1px solid color-mix(in srgb, #e53e3e 25%, transparent);
  color: #e53e3e;
  font-size: 0.875rem;
}

.retry {
  margin: 0 0 0 auto;
  width: auto;
  height: 1.8rem;
  padding: 0 0.7rem;
  font-size: 0.75rem;
  background: transparent;
  border-color: currentColor;
  color: inherit;
}
</style>

<script setup lang="ts">
import { computed, defineAsyncComponent, ref, watch } from 'vue'
import { useRoute } from 'vue-router'
import { useAuthStore } from '@/modules/Auth/auth.store'
import { RoleCode } from '@/modules/Auth/types/auth.types'
import { useTodolistStore } from '../todolist.store'

const ModuleTodoPanel = defineAsyncComponent(() => import('./ModuleTodoPanel.vue'))

const route = useRoute()
const auth = useAuthStore()
const store = useTodolistStore()

const open = ref(false)
const button = ref<HTMLButtonElement | null>(null)

// Figé : pendant la transition vers une autre page, l'adresse désigne déjà le module suivant.
const moduleCode = route.meta.requireModule as string | undefined

// L'API To-do exige le rôle USER, même pour lire. Pas de bouton dans la To-do elle-même.
const visible = computed(() => !!moduleCode && moduleCode !== 'todolist' && auth.hasModuleAccess('todolist', RoleCode.USER))
const remaining = computed(() => store.listsOf(moduleCode ?? '').reduce((sum, list) => sum + store.remainingOf(list.id), 0))

watch(visible, value => {
  if (value) store.ensureLoaded()
  else open.value = false
}, { immediate: true })
</script>

<template>
  <div v-if="visible && moduleCode">
    <button
      ref="button"
      type="button"
      class="todo-button"
      :class="{ open }"
      :aria-expanded="open"
      aria-label="To-do du module"
      title="To-do du module"
      @click="open = !open"
    >
      <i class="mdi mdi-format-list-checks" aria-hidden="true" />
      <span v-if="remaining" class="count">{{ remaining }}</span>
    </button>

    <ModuleTodoPanel :open="open" :module-code="moduleCode" :opener="button" @close="open = false" />
  </div>
</template>

<style lang="scss" scoped>
.todo-button {
  flex: none;
  margin: 0;
  width: auto;
  height: 2rem;
  padding: 0 0.6rem;
  display: inline-flex;
  align-items: center;
  gap: 0.35rem;
  border: 0;
  border-radius: 8px;
  background: transparent;
  color: var(--pico-muted-color);
  font-size: 1.15rem;

  &:hover { background: color-mix(in srgb, var(--pico-muted-border-color) 45%, transparent); color: inherit; }
  &.open { color: var(--pico-primary); }
}

.count { font-size: 0.75rem; font-weight: 600; }
</style>

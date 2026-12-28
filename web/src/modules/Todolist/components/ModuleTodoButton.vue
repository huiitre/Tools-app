<script setup lang="ts">
import { computed, defineAsyncComponent, ref, watch } from 'vue'
import { useRoute } from 'vue-router'
import { useAuthStore } from '@/modules/Auth/auth.store'
import { RoleCode } from '@/modules/Auth/types/auth.types'
import { useTodolistStore } from '../todolist.store'
import TodoHeaderButton from './TodoHeaderButton.vue'

const ModuleTodoPanel = defineAsyncComponent(() => import('./ModuleTodoPanel.vue'))

const route = useRoute()
const auth = useAuthStore()
const store = useTodolistStore()

const open = ref(false)
const button = ref<InstanceType<typeof TodoHeaderButton> | null>(null)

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
    <TodoHeaderButton ref="button" :open="open" label="To-do du module" :count="remaining" @toggle="open = !open" />

    <ModuleTodoPanel :open="open" :module-code="moduleCode" :opener="button?.element ?? null" @open="open = true" @close="open = false" />
  </div>
</template>

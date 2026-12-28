<script setup lang="ts">
import { ref } from 'vue'
import toast from '@/services/toast'
import { useTodolistStore } from '../todolist.store'
import { nextListColor } from '../utils/todolist.utils'
import { errorMessage } from '@/services/errorMessage'

const props = defineProps<{
  placeholder: string
  // Module auquel lier la nouvelle liste ; absent sur la page To-do.
  moduleCode?: string
}>()

const emit = defineEmits<{ created: [todolistId: number] }>()

const store = useTodolistStore()

const newName = ref('')
const creating = ref(false)

async function create() {
  const name = newName.value.trim()
  if (!name) return
  creating.value = true
  try {
    const created = await store.createList(name, nextListColor(store.todolists), false, props.moduleCode)
    newName.value = ''
    if (created) emit('created', created.id)
  } catch (error: any) {
    toast.error(errorMessage(error, 'Impossible de créer la liste.'))
  } finally {
    creating.value = false
  }
}
</script>

<template>
  <form class="create" @submit.prevent="create">
    <input v-model="newName" type="text" maxlength="255" :placeholder="placeholder" aria-label="Nom de la nouvelle liste" :disabled="creating">
    <button type="submit" class="create-btn" title="Créer la liste" aria-label="Créer la liste" :disabled="creating || !newName.trim()">
      <i class="mdi mdi-plus" aria-hidden="true" />
    </button>
  </form>
</template>

<style lang="scss" scoped>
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
</style>

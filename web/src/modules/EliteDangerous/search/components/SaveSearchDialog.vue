<script setup lang="ts">
import { ref } from 'vue'
import { ApiException } from '@/services/ApiException'
import toast from '@/services/toast'
import DialogFrame from '@/modules/EliteDangerous/engineering/components/DialogFrame.vue'
import { useBodySearchStore } from '../store/bodySearch.store'

defineProps<{ canModerate: boolean }>()
const emit = defineEmits<{ close: [] }>()
const store = useBodySearchStore()
const name = ref(store.activeSearch?.name ?? '')
const system = ref(false)
const saving = ref(false)

async function save() {
  saving.value = true
  try {
    await store.saveAs(name.value.trim(), system.value)
    toast.success('Recherche enregistrée')
    emit('close')
  } catch (error) {
    toast.error(error instanceof ApiException ? error.message : "Erreur lors de l'enregistrement")
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <DialogFrame label="Enregistrer la recherche" eyebrow="Corps célestes" title="Enregistrer la recherche" @close="emit('close')">
    <form id="save-search" class="content" @submit.prevent="save">
      <label>Nom <input v-model="name" type="text" maxlength="100" required autofocus></label>
      <label v-if="canModerate">
        <input v-model="system" type="checkbox"> Recherche système : visible par tous, sans départ ni arrivée
      </label>
    </form>
    <template #footer>
      <button type="submit" form="save-search" :aria-busy="saving" :disabled="saving || !name.trim()">Enregistrer</button>
    </template>
  </DialogFrame>
</template>

<style lang="scss" scoped>
.content { display: grid; gap: 0.6rem; margin: 0; padding: 1rem; }
label { margin: 0; font-size: 0.8rem; }
input[type='text'] { height: 2.1rem; margin: 0.25rem 0 0; font-size: 0.85rem; }
button { width: auto; margin: 0 0 0 auto; padding: 0.4rem 1rem; font-size: 0.82rem; }
</style>

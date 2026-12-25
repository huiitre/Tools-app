<script setup lang="ts">
import { computed, ref } from 'vue'
import { ApiException } from '@/services/ApiException'
import toast from '@/services/toast'
import { useAuthStore } from '@/modules/Auth/auth.store'
import { RoleCode } from '@/modules/Auth/types/auth.types'
import { useBodySearchStore } from '../store/bodySearch.store'
import SaveSearchDialog from './SaveSearchDialog.vue'

const store = useBodySearchStore()
const auth = useAuthStore()
const canSave = computed(() => auth.hasModuleAccess('elite_dangerous', RoleCode.USER))
const canModerate = computed(() => auth.hasModuleAccess('elite_dangerous', RoleCode.MODERATOR))
const canEditActive = computed(() => store.activeSearch !== null && (store.activeSearch.code ? canModerate.value : canSave.value))
const saving = ref(false)
const showSaveDialog = ref(false)

async function attempt(action: () => Promise<void>, done: string) {
  saving.value = true
  try {
    await action()
    toast.success(done)
  } catch (error) {
    toast.error(error instanceof ApiException ? error.message : "Erreur lors de l'enregistrement")
  } finally {
    saving.value = false
  }
}

function update() {
  const search = store.activeSearch
  if (!search) return
  if (search.code && !confirm(`« ${search.name} » est une recherche système : la modifier pour tout le monde ?`)) return
  void attempt(store.updateActive, 'Recherche modifiée')
}

function remove() {
  const search = store.activeSearch
  if (!search) return
  const question = search.code
    ? `« ${search.name} » est une recherche système. La supprimer pour tout le monde ? Les boutons du site qui l'ouvrent ne marcheront plus.`
    : `Supprimer la recherche « ${search.name} » ?`
  if (confirm(question)) void attempt(store.removeActive, 'Recherche supprimée')
}
</script>

<template>
  <div class="bar">
    <div class="options">
      <button
        v-for="search in store.searches"
        :key="search.id"
        type="button"
        class="option"
        :class="{ active: store.activeSearch?.id === search.id }"
        :title="search.code ? 'Recherche système, visible par tous' : 'Ma recherche'"
        @click="store.applySearch(search)"
      >
        <i class="mdi" :class="search.code ? 'mdi-earth' : 'mdi-account-outline'" aria-hidden="true" />
        {{ search.name }}<template v-if="store.activeSearch?.id === search.id && store.activeSearchChanged"> *</template>
      </button>
    </div>
    <div v-if="canSave" class="actions">
      <button v-if="canEditActive && store.activeSearchChanged" type="button" class="option" :disabled="saving" @click="update">Enregistrer</button>
      <button type="button" class="option" :disabled="saving" @click="showSaveDialog = true">Enregistrer sous…</button>
      <button v-if="canEditActive" type="button" class="icon-button" title="Supprimer cette recherche" :disabled="saving" @click="remove">
        <i class="mdi mdi-delete-outline" aria-hidden="true" />
      </button>
    </div>
    <SaveSearchDialog v-if="showSaveDialog" :can-moderate="canModerate" @close="showSaveDialog = false" />
  </div>
</template>

<style lang="scss" scoped>
@use '../../engineering/components/engineering.scss';

.bar { display: flex; flex-wrap: wrap; align-items: center; justify-content: space-between; gap: 0.5rem 1rem; }
.actions { display: flex; align-items: center; gap: 0.3rem; }
</style>

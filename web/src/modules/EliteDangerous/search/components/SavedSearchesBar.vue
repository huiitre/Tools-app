<script setup lang="ts">
import { computed, ref } from 'vue'
import toast from '@/services/toast'
import { useAuthStore } from '@/modules/Auth/auth.store'
import { RoleCode } from '@/modules/Auth/types/auth.types'
import type { SearchPageStore } from '../store/searchPage.types'
import SaveSearchDialog from './SaveSearchDialog.vue'
import { errorMessage } from '@/services/errorMessage'

// what : ce qui est cherché, en titre de la fenêtre d'enregistrement.
const props = defineProps<{ store: SearchPageStore; what: string }>()
const auth = useAuthStore()
const canSave = computed(() => auth.hasModuleAccess('elite_dangerous', RoleCode.USER))
const canModerate = computed(() => auth.hasModuleAccess('elite_dangerous', RoleCode.MODERATOR))
const canEditActive = computed(() => props.store.activeSearch !== null && (props.store.activeSearch.code ? canModerate.value : canSave.value))
const saving = ref(false)
const showSaveDialog = ref(false)

async function attempt(action: () => Promise<void>, done: string) {
  saving.value = true
  try {
    await action()
    toast.success(done)
  } catch (error) {
    toast.error(errorMessage(error, "Erreur lors de l'enregistrement"))
  } finally {
    saving.value = false
  }
}

function update() {
  const search = props.store.activeSearch
  if (!search) return
  if (search.code && !confirm(`« ${search.name} » est une recherche système : la modifier pour tout le monde ?`)) return
  void attempt(props.store.updateActive, 'Recherche modifiée')
}

function remove() {
  const search = props.store.activeSearch
  if (!search) return
  const question = search.code
    ? `« ${search.name} » est une recherche système. La supprimer pour tout le monde ? Les boutons du site qui l'ouvrent ne marcheront plus.`
    : `Supprimer la recherche « ${search.name} » ?`
  if (confirm(question)) void attempt(props.store.removeActive, 'Recherche supprimée')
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
    <SaveSearchDialog v-if="showSaveDialog" :store="store" :what="what" :can-moderate="canModerate" @close="showSaveDialog = false" />
  </div>
</template>

<style lang="scss" scoped>
@use '../../engineering/components/engineering.scss';

.bar { display: flex; flex-wrap: wrap; align-items: center; justify-content: space-between; gap: 0.5rem 1rem; }
.actions { display: flex; align-items: center; gap: 0.3rem; }
</style>

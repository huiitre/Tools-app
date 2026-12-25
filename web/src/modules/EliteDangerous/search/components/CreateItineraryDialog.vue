<script setup lang="ts">
import { ref } from 'vue'
import { useRouter } from 'vue-router'
import { ApiException } from '@/services/ApiException'
import toast from '@/services/toast'
import DialogFrame from '@/modules/EliteDangerous/engineering/components/DialogFrame.vue'
import { useShipStore } from '@/modules/EliteDangerous/ship/store/ship.store'
import { useBodySearchStore } from '../store/bodySearch.store'

const RANGE_STORAGE_KEY = 'elite_route_range'

const emit = defineEmits<{ close: [] }>()
const store = useBodySearchStore()
const router = useRouter()
const name = ref(`${store.activeSearch?.name ?? 'Recherche'}, ${store.searchedFrom}`.slice(0, 100))
// Dernière portée utilisée, sinon celle du vaisseau piloté.
const shipRange = useShipStore().info?.maxJumpRangeLy
const range = ref<number | null>(Number(localStorage.getItem(RANGE_STORAGE_KEY)) || (shipRange ? Math.floor(shipRange) : null))
const creating = ref(false)

async function create() {
  if (!range.value) return
  creating.value = true
  try {
    const { id, source } = await store.createItinerary(name.value.trim(), range.value)
    localStorage.setItem(RANGE_STORAGE_KEY, String(range.value))
    if (source.toLowerCase() === store.searchedFrom.toLowerCase()) toast.success('Itinéraire créé')
    else toast.success(`Itinéraire créé au départ de ${source} : Spansh ne connaît pas encore ${store.searchedFrom}`)
    emit('close')
    await router.push({ name: 'elite_dangerous_itinerary', query: { open: id } })
  } catch (error) {
    toast.error(error instanceof ApiException ? error.message : "Erreur lors de la création de l'itinéraire")
  } finally {
    creating.value = false
  }
}
</script>

<template>
  <DialogFrame
    label="Créer l'itinéraire"
    :eyebrow="`${store.chosenSystems.length} systèmes, depuis ${store.searchedFrom}`"
    title="Créer l'itinéraire"
    @close="emit('close')"
  >
    <form id="create-itinerary" class="content" @submit.prevent="create">
      <label>Nom <input v-model="name" type="text" maxlength="100" required></label>
      <label>
        Portée de saut (al)
        <input v-model.number="range" type="number" min="1" max="500" step="any" required>
        <small v-if="shipRange">Vaisseau actuel, à vide : {{ shipRange.toLocaleString('fr-FR', { maximumFractionDigits: 1 }) }} al</small>
      </label>
    </form>
    <template #footer>
      <small>Spansh met les systèmes dans l'ordre le plus court.</small>
      <button type="submit" form="create-itinerary" :aria-busy="creating" :disabled="creating || !range || !name.trim()">Créer</button>
    </template>
  </DialogFrame>
</template>

<style lang="scss" scoped>
.content { display: grid; grid-template-columns: minmax(0, 1fr) 12rem; gap: 0.8rem; margin: 0; padding: 1rem; }
label { margin: 0; font-size: 0.8rem; }
input { height: 2.1rem; margin: 0.25rem 0 0; font-size: 0.85rem; }
small { color: var(--pico-muted-color); font-size: 0.75rem; }
button { width: auto; margin: 0 0 0 auto; padding: 0.4rem 1rem; font-size: 0.82rem; }
</style>

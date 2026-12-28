<script setup lang="ts">
import { ref, onMounted, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useItineraryStore } from './store/itinerary.store'
import ItineraryList from './components/ItineraryList.vue'
import ItineraryTracker from './components/ItineraryTracker.vue'
import ImportModal from './components/ImportModal.vue'
import { startItineraryOverlay } from './overlay/itineraryOverlay.bridge'
import toast from '@/services/toast'
import { errorMessage } from '@/services/errorMessage'

const store = useItineraryStore()
const route = useRoute()
const router = useRouter()
startItineraryOverlay()
store.openDisplayedItinerary()

const showImportModal = ref(false)

onMounted(async () => {
  try {
    await store.fetchItineraries()
  } catch {
    toast.error('Erreur lors du chargement des itinéraires')
  }
  await openRequested()
})

// ?open=<id> : itinéraire demandé ailleurs (page Recherche, assistant IA), page déjà ouverte ou non.
async function openRequested() {
  const requested = route.query.open
  if (typeof requested !== 'string') return
  await router.replace({ query: {} })
  await onSelect(requested)
}

watch(() => route.query.open, openRequested)

async function onSelect(id: string) {
  try {
    await store.loadItinerary(id)
    followOpenedRoute()
  } catch {
    toast.error("Erreur lors du chargement de l'itinéraire")
  }
}

// La route ouverte suit la position en jeu, sauf si l'overlay en affiche une autre : celle-là garde la main.
function followOpenedRoute() {
  const itinerary = store.currentItinerary
  if (!itinerary || store.isTracked(itinerary.id)) return
  if (store.displayedItinerary && !store.isDisplayed(itinerary.id)) return
  store.trackUnlessPaused(itinerary)
}

async function onDelete(id: string) {
  if (!confirm('Supprimer cet itinéraire ?')) return
  try {
    await store.removeItinerary(id)
    toast.success('Itinéraire supprimé')
  } catch (error) {
    toast.error(errorMessage(error, 'Erreur lors de la suppression'))
  }
}

// Plusieurs itinéraires créés : la liste reste affichée, à l'utilisateur de choisir.
async function onImported(ids: string[]) {
  showImportModal.value = false
  if (ids.length === 1) await onSelect(ids[0])
}
</script>

<template>
  <div class="itinerary-page">
    <Transition name="fade" mode="out-in">
      <ItineraryTracker
        v-if="store.currentItinerary"
        :key="store.currentItinerary.id"
        :itinerary="store.currentItinerary"
      />
      <ItineraryList
        v-else
        :itineraries="store.itineraries"
        :loading="store.loading"
        @select="onSelect"
        @delete="onDelete"
        @import="showImportModal = true"
      />
    </Transition>

    <ImportModal
      v-if="showImportModal"
      @close="showImportModal = false"
      @imported="onImported"
    />
  </div>
</template>

<style lang="scss" scoped>
.itinerary-page {
  height: 100%;
  display: flex;
  flex-direction: column;
}

.fade-enter-active,
.fade-leave-active {
  transition: opacity 0.15s ease;
}
.fade-enter-from,
.fade-leave-to {
  opacity: 0;
}
</style>
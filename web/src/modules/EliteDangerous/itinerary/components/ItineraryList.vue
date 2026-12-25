<script setup lang="ts">
import { computed } from 'vue'
import type { ItinerarySummary } from '../types/itinerary.types'
import { useItineraryStore } from '../store/itinerary.store'
import { visibleItineraries } from '../utils/itineraryListView'
import ItineraryTypeBadge from './ItineraryTypeBadge.vue'
import ItineraryListFilters from './ItineraryListFilters.vue'

const props = defineProps<{
  itineraries: ItinerarySummary[]
  loading: boolean
}>()

const emit = defineEmits<{
  (e: 'select', id: string): void
  (e: 'delete', id: string): void
  (e: 'import'): void
}>()

function progress(exp: ItinerarySummary) {
  if (!exp.totalSystems) return 0
  return Math.round((exp.currentSystemIndex / exp.totalSystems) * 100)
}

function formatDate(iso: string) {
  return new Date(iso).toLocaleDateString('fr-FR', {
    day: '2-digit', month: 'short', year: 'numeric',
  })
}

const store = useItineraryStore()
const visible = computed(() => visibleItineraries(props.itineraries, store.selectedTypes, store.sort))
</script>

<template>
  <div class="itinerary-page">
    <!-- TOOLBAR -->
    <div class="toolbar">
      <ItineraryListFilters v-if="itineraries.length" :itineraries="itineraries" :visible-count="visible.length" />
      <router-link class="btn-import" :to="{ name: 'elite_dangerous_search_bodies', query: { search: 'stratum' } }">
        <span class="mdi mdi-magnify" />
        Route Stratum
      </router-link>
      <button class="btn-import" @click="emit('import')">
        <span class="mdi mdi-upload" />
        Importer un itinéraire
      </button>
    </div>

    <!-- LOADING -->
    <div v-if="loading" class="empty-state">
      <span aria-busy="true" />
    </div>

    <!-- EMPTY -->
    <div v-else-if="!itineraries.length" class="empty-state">
      <span class="mdi mdi-rocket-launch empty-icon" />
      <p class="empty-text">Aucun itinéraire enregistré</p>
      <p class="empty-hint">Importez un fichier JSON depuis Spansh pour commencer</p>
    </div>

    <div v-else-if="!visible.length" class="empty-state">
      <p class="empty-text">Aucun itinéraire de ce type</p>
    </div>

    <!-- GRID -->
    <div v-else class="itinerary-grid">
      <article
        v-for="exp in visible"
        :key="exp.id"
        class="itinerary-card"
        @click="emit('select', exp.id)"
      >
        <div class="card-header">
          <span class="card-name">{{ exp.name }}</span>
          <ItineraryTypeBadge :type="exp.type" />
        </div>

        <div class="card-progress">
          <progress :value="progress(exp)" max="100" />
          <span class="card-progress-label">
            {{ exp.currentSystemIndex }} / {{ exp.totalSystems }} systèmes · {{ progress(exp) }}%
          </span>
        </div>

        <div class="card-footer">
          <span class="card-date">{{ formatDate(exp.updatedAt) }}</span>
          <div class="card-actions">
            <span
              class="mdi mdi-delete-outline action"
              title="Supprimer"
              @click.stop="emit('delete', exp.id)"
            />
          </div>
          <span class="card-source">{{ exp.source }}</span>
        </div>
      </article>
    </div>
  </div>
</template>

<style lang="scss" scoped>
.itinerary-page {
  padding: 1.5rem;
}

.toolbar {
  display: flex;
  align-items: flex-start;
  gap: 1rem;
  margin-bottom: 1.5rem;
}

.btn-import {
  flex-shrink: 0;
  width: auto;
  margin: 0;
  display: inline-flex;
  align-items: center;
  gap: 0.4rem;
  padding: 0.5rem 1rem;
  font-size: 0.875rem;
  border-radius: var(--pico-border-radius);
  background: var(--pico-form-element-background-color);
  color: var(--pico-form-element-color);
  border: 1px solid var(--pico-form-element-border-color);
  cursor: pointer;
  text-decoration: none;
  font-weight: 500;
  transition: border-color 0.2s, color 0.2s;

  &:hover {
    border-color: var(--pico-primary);
    color: var(--pico-primary);
  }
}

// Boutons poussés à droite, le premier entraîne le suivant.
a.btn-import { margin-left: auto; }

.empty-state {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  padding: 5rem 2rem;
  text-align: center;
}

.empty-icon {
  font-size: 3.5rem;
  margin-bottom: 1rem;
  opacity: 0.4;
  color: var(--pico-muted-color);
}

.empty-text {
  color: var(--pico-color);
  font-size: 1.1rem;
  margin-bottom: 0.25rem;
}

.empty-hint {
  color: var(--pico-muted-color);
  font-size: 0.875rem;
}

.itinerary-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(280px, 1fr));
  gap: 1rem;
}

.itinerary-card {
  background: var(--pico-card-background-color);
  border: 1px solid var(--pico-card-border-color);
  border-radius: var(--pico-border-radius);
  padding: 1rem;
  cursor: pointer;
  transition: border-color 0.2s, box-shadow 0.2s;
  display: flex;
  flex-direction: column;
  gap: 0.75rem;

  &:hover {
    border-color: var(--pico-primary-border);
    box-shadow: var(--pico-card-box-shadow);

    .card-actions { opacity: 1; }
  }
}

.card-header {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: 0.4rem;
}

.card-name {
  font-weight: 600;
  font-size: 0.95rem;
  // Nom affiché en entier, même sans espace où couper.
  overflow-wrap: anywhere;
}

.card-source {
  font-size: 0.7rem;
  color: var(--pico-muted-color);
  background: var(--pico-card-sectioning-background-color);
  padding: 0.1rem 0.45rem;
  border-radius: 0.75rem;
  text-transform: capitalize;
  flex-shrink: 0;
}

.card-progress {
  display: flex;
  flex-direction: column;
  gap: 0.2rem;

  progress { width: 100%; margin: 0; }
}

.card-progress-label {
  font-size: 0.75rem;
  color: var(--pico-muted-color);
}

.card-footer {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  // Cartes d'une même ligne de hauteurs différentes : pied toujours en bas.
  margin-top: auto;
}

.card-date {
  font-size: 0.75rem;
  color: var(--pico-muted-color);
}

.card-actions {
  display: flex;
  gap: 0.5rem;
  margin-left: auto;
  opacity: 0;
  transition: opacity 0.15s;
}

.action {
  font-size: 1.1rem;
  cursor: pointer;
  color: var(--pico-muted-color);
  opacity: 0.7;
  transition: color 0.15s, opacity 0.15s;

  &:hover {
    opacity: 1;
    color: var(--pico-del-color);
  }
}
</style>

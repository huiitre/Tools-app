<script setup lang="ts">
import { computed } from 'vue'
import { useItineraryStore } from '../store/itinerary.store'
import { ITINERARY_TYPE_LABELS } from '../types/itinerary.types'
import type { ItinerarySummary, ItineraryType } from '../types/itinerary.types'
import { ITINERARY_SORT_LABELS } from '../utils/itineraryListView'
import type { ItinerarySortKey } from '../utils/itineraryListView'

// Tri et filtre de la liste, sur le modèle de ceux des ateliers Dofus (WorkshopListFilters.vue).
const props = defineProps<{
  // Avant filtre : base des compteurs des boutons.
  itineraries: ItinerarySummary[]
  visibleCount: number
}>()

const store = useItineraryStore()

const types = Object.keys(ITINERARY_TYPE_LABELS) as ItineraryType[]
const sortKeys = Object.keys(ITINERARY_SORT_LABELS) as ItinerarySortKey[]

// Changer de critère part du sens le plus utile : dates récentes d'abord, noms de A à Z.
const sortKey = computed({
  get: () => store.sort.key,
  set: (key: ItinerarySortKey) => store.setSort({ key, descending: key !== 'name' }),
})

function toggleDirection() {
  store.setSort({ key: store.sort.key, descending: !store.sort.descending })
}

function countOf(type: ItineraryType): number {
  return props.itineraries.filter(itinerary => itinerary.type === type).length
}
</script>

<template>
  <div class="filters">
    <div class="row">
      <div class="sort">
        <select v-model="sortKey" aria-label="Trier par">
          <option v-for="key in sortKeys" :key="key" :value="key">{{ ITINERARY_SORT_LABELS[key] }}</option>
        </select>
        <button type="button" class="direction" :title="store.sort.descending ? 'Décroissant' : 'Croissant'" @click="toggleDirection">
          <i class="mdi" :class="store.sort.descending ? 'mdi-sort-descending' : 'mdi-sort-ascending'" />
        </button>
      </div>

      <span class="count"><strong>{{ visibleCount }}</strong> / {{ itineraries.length }} itinéraires</span>

      <button v-if="store.selectedTypes.length" type="button" class="clear" @click="store.clearTypes()">Effacer les filtres</button>
    </div>

    <div class="row">
      <button
        v-for="type in types"
        :key="type"
        type="button"
        class="type-tab"
        :class="{ active: store.selectedTypes.includes(type) }"
        :aria-pressed="store.selectedTypes.includes(type)"
        @click="store.toggleType(type)"
      >
        {{ ITINERARY_TYPE_LABELS[type] }}
        <span v-if="countOf(type)" class="count-badge">{{ countOf(type) }}</span>
      </button>
    </div>
  </div>
</template>

<style lang="scss" scoped>
.filters {
  display: flex;
  flex-direction: column;
  gap: 1rem;
  min-width: 0;
}

.row {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 0.5rem;
}

.sort {
  display: flex;
  gap: 0.25rem;

  select {
    width: auto;
    min-width: 170px;
    height: 2rem;
    margin: 0;
    padding: 0 2rem 0 0.5rem;
    font-size: 0.75rem;
  }
}

.direction {
  display: flex;
  align-items: center;
  justify-content: center;
  width: 2rem;
  height: 2rem;
  margin: 0;
  padding: 0;
  border: 1px solid var(--pico-form-element-border-color);
  background: var(--pico-form-element-background-color);
  color: var(--pico-form-element-color);
  font-size: 1rem;

  &:hover {
    border-color: var(--pico-primary);
    color: var(--pico-primary);
  }
}

.count {
  padding-left: 0.5rem;
  border-left: 1px solid var(--pico-muted-border-color);
  color: var(--pico-muted-color);
  font-size: 0.75rem;
  white-space: nowrap;

  strong { color: var(--pico-primary); }
}

.clear {
  width: auto;
  margin: 0;
  padding: 0.4rem 0.8rem;
  border: 1px solid var(--pico-card-border-color);
  border-radius: 6px;
  background: transparent;
  color: var(--pico-muted-color);
  font-size: 0.78rem;

  &:hover {
    border-color: var(--pico-contrast);
    color: var(--pico-contrast);
  }
}

.type-tab {
  position: relative;
  width: auto;
  margin: 0;
  padding: 0.35rem 0.8rem;
  border: 1px solid var(--pico-card-border-color);
  border-radius: 999px;
  background: transparent;
  color: var(--pico-muted-color);
  font-size: 0.78rem;
  font-weight: 500;

  &:hover {
    border-color: var(--pico-primary);
    color: var(--pico-contrast);
  }

  &.active {
    border-color: var(--pico-primary);
    color: var(--pico-primary);
    font-weight: 700;
  }
}

.count-badge {
  position: absolute;
  top: -0.55rem;
  right: -0.2rem;
  color: var(--pico-primary);
  font-size: 0.7rem;
  font-weight: 800;
  line-height: 1;
}
</style>

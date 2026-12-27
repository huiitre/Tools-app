<script setup lang="ts">
import { computed, ref } from 'vue'
import MealModal from '../meals/components/MealModal.vue'
import { useMealsStore } from '../meals/store/meals.store'
import type { Meal } from '../meals/types/meals.types'
import WeightChart from '../weightLogs/components/WeightChart.vue'
import WeightLogList from '../weightLogs/components/WeightLogList.vue'
import WeightLogModal from '../weightLogs/components/WeightLogModal.vue'
import { useWeightLogsStore } from '../weightLogs/store/weightLogs.store'
import type { WeightLog } from '../weightLogs/types/weightLogs.types'
import HealthCalendar from './components/HealthCalendar.vue'

const VIEW_KEY = 'health.trackingView'

const VIEWS = [
  { key: 'chart', label: 'Graphique', icon: 'mdi-chart-line' },
  { key: 'calendar', label: 'Calendrier', icon: 'mdi-calendar-month' },
  { key: 'list', label: 'Pesées', icon: 'mdi-format-list-bulleted' },
]

const weightStore = useWeightLogsStore()
const mealStore = useMealsStore()
const savedView = localStorage.getItem(VIEW_KEY)
const view = ref(VIEWS.some(item => item.key === savedView) ? savedView : 'chart')
const editedWeight = ref<WeightLog | null>(null)
const editedMeal = ref<Meal | null>(null)

const error = computed(() => weightStore.error ?? mealStore.error)
const loaded = computed(() => weightStore.loaded && mealStore.loaded)

function selectView(key: string) {
  view.value = key
  localStorage.setItem(VIEW_KEY, key)
}

function retry() {
  if (weightStore.error) weightStore.reload()
  if (mealStore.error) mealStore.reload()
}
</script>

<template>
  <div class="tracking-page">
    <div class="views" role="group" aria-label="Affichage">
      <button v-for="item in VIEWS" :key="item.key" type="button" :class="{ active: view === item.key }" :aria-pressed="view === item.key" @click="selectView(item.key)">
        <i :class="['mdi', item.icon]" aria-hidden="true" /> {{ item.label }}
      </button>
    </div>

    <p v-if="error">{{ error }} <a href="#" @click.prevent="retry">Réessayer</a></p>
    <p v-else-if="!loaded" aria-busy="true">Chargement…</p>
    <HealthCalendar
      v-else-if="view === 'calendar'"
      :weight-logs="weightStore.weightLogs"
      :meals="mealStore.meals"
      @edit-weight="editedWeight = $event"
      @edit-meal="editedMeal = $event"
    />
    <p v-else-if="!weightStore.weightLogs.length">Aucune pesée pour l'instant.</p>
    <WeightChart v-else-if="view === 'chart'" :weight-logs="weightStore.weightLogs" />
    <WeightLogList v-else :weight-logs="weightStore.weightLogs" @edit="editedWeight = $event" />

    <WeightLogModal v-if="editedWeight" :weight-log="editedWeight" @close="editedWeight = null" />
    <MealModal v-if="editedMeal" :meal="editedMeal" @close="editedMeal = null" />
  </div>
</template>

<style lang="scss" scoped>
.tracking-page {
  display: flex;
  flex-direction: column;
  gap: 1rem;

  p { margin: 0; color: var(--pico-muted-color); }
}

.views {
  display: flex;
  align-self: flex-start;
  width: auto;
  gap: 0.25rem;

  button {
    flex: none;
    margin: 0;
    width: auto;
    padding: 0.35rem 0.6rem;
    background: transparent;
    border: 1px solid transparent;
    border-radius: var(--pico-border-radius);
    color: var(--pico-muted-color);
    font-size: 0.875rem;

    &.active { border-color: var(--pico-muted-border-color); color: var(--pico-primary); }
  }
}
</style>

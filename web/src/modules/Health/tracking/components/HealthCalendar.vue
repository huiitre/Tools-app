<script setup lang="ts">
import { computed, ref } from 'vue'
import MealList from '../../meals/components/MealList.vue'
import type { Meal } from '../../meals/types/meals.types'
import { MOMENT_LABELS } from '../../meals/utils/meals.utils'
import { dateOfKey, dayKey } from '../../shared/utils/dates'
import type { WeightLog } from '../../weightLogs/types/weightLogs.types'
import { formatDelta, formatMeasure } from '../../weightLogs/utils/weightLogs.utils'
import { monthWeeks, weekWeight } from '../utils/calendar.utils'

// Repas et poids d'un mois, pour voir si une baisse correspond à ce qui a été mangé. Un clic sur un jour en montre le détail.
const props = defineProps<{ weightLogs: WeightLog[]; meals: Meal[] }>()
const emit = defineEmits<{
  (e: 'editWeight', weightLog: WeightLog): void
  (e: 'editMeal', meal: Meal): void
}>()

const WEEK_DAYS = ['lun.', 'mar.', 'mer.', 'jeu.', 'ven.', 'sam.', 'dim.']
const HIDDEN_KEY = 'health.calendarHidden'

type Layer = 'meals' | 'weight'
const LAYERS: { key: Layer; label: string }[] = [
  { key: 'meals', label: 'Repas' },
  { key: 'weight', label: 'Poids' },
]

const hidden = ref<string[]>((localStorage.getItem(HIDDEN_KEY) ?? '').split(',').filter(Boolean))
const showMeals = computed(() => !hidden.value.includes('meals'))
const showWeight = computed(() => !hidden.value.includes('weight'))

function toggle(layer: Layer) {
  hidden.value = hidden.value.includes(layer) ? hidden.value.filter(item => item !== layer) : [...hidden.value, layer]
  localStorage.setItem(HIDDEN_KEY, hidden.value.join(','))
}

const today = dayKey(new Date())

// S'ouvre sur le jour du dernier repas ou de la dernière pesée.
const lastDays = [props.meals[0]?.eatenOn, props.weightLogs[0] && dayKey(new Date(props.weightLogs[0].logDate))].filter(Boolean).sort()
const selectedDay = ref(lastDays[lastDays.length - 1] ?? today)
const opening = dateOfKey(selectedDay.value)
const month = ref(new Date(opening.getFullYear(), opening.getMonth(), 1))

function groupByDay<T>(items: T[], keyOf: (item: T) => string): Map<string, T[]> {
  const groups = new Map<string, T[]>()
  // Listes reçues de la plus récente à la plus ancienne : la journée se lit dans l'autre sens.
  for (const item of [...items].reverse()) {
    const group = groups.get(keyOf(item))
    if (group) group.push(item)
    else groups.set(keyOf(item), [item])
  }
  return groups
}

const weightsByDay = computed(() => groupByDay(props.weightLogs, weightLog => dayKey(new Date(weightLog.logDate))))
const mealsByDay = computed(() => groupByDay(props.meals, meal => meal.eatenOn))

const label = computed(() => month.value.toLocaleDateString('fr-FR', { month: 'long', year: 'numeric' }))
const weeks = computed(() => monthWeeks(month.value.getFullYear(), month.value.getMonth()).map(days => ({
  key: days[0].key,
  weight: showWeight.value ? weekWeight(props.weightLogs, days[0].key) : null,
  days: days.map(day => ({
    ...day,
    weightLogs: showWeight.value ? weightsByDay.value.get(day.key) ?? [] : [],
    meals: showMeals.value ? mealsByDay.value.get(day.key) ?? [] : [],
  })),
})))

const selectedLabel = computed(() => dateOfKey(selectedDay.value).toLocaleDateString('fr-FR', { weekday: 'long', day: 'numeric', month: 'long', year: 'numeric' }))
const selectedWeights = computed(() => weightsByDay.value.get(selectedDay.value) ?? [])
const selectedMeals = computed(() => mealsByDay.value.get(selectedDay.value) ?? [])

const timeOf = (weightLog: WeightLog) => new Date(weightLog.logDate).toLocaleTimeString('fr-FR', { hour: '2-digit', minute: '2-digit' })

function move(offset: number) {
  month.value = new Date(month.value.getFullYear(), month.value.getMonth() + offset, 1)
}
</script>

<template>
  <div class="calendar">
    <div class="toolbar">
      <div class="month">
        <button type="button" aria-label="Mois précédent" @click="move(-1)"><i class="mdi mdi-chevron-left" aria-hidden="true" /></button>
        <strong>{{ label }}</strong>
        <button type="button" aria-label="Mois suivant" @click="move(1)"><i class="mdi mdi-chevron-right" aria-hidden="true" /></button>
      </div>
      <div class="layers">
        <label v-for="layer in LAYERS" :key="layer.key">
          <input type="checkbox" :checked="!hidden.includes(layer.key)" @change="toggle(layer.key)" /> {{ layer.label }}
        </label>
      </div>
    </div>

    <div class="days">
      <span v-for="name in WEEK_DAYS" :key="name" class="week-day">{{ name }}</span>
      <template v-for="week in weeks" :key="week.key">
        <button
          v-for="day in week.days"
          :key="day.key"
          type="button"
          class="day"
          :class="{ outside: !day.inMonth, today: day.key === today, selected: day.key === selectedDay }"
          :aria-pressed="day.key === selectedDay"
          @click="selectedDay = day.key"
        >
          <span class="number">{{ day.day }}</span>
          <span v-for="weightLog in day.weightLogs" :key="weightLog.id" class="weight">{{ formatMeasure(weightLog.weight) }}</span>
          <span v-for="meal in day.meals" :key="meal.id" class="meal" :title="`${MOMENT_LABELS[meal.moment]} : ${meal.description}`">{{ meal.description }}</span>
        </button>
        <div v-if="week.weight" class="week-weight">
          Moyenne de la semaine : <strong>{{ formatMeasure(Math.round(week.weight.average * 10) / 10) }} kg</strong>
          <span v-if="week.weight.delta !== null" :class="{ up: week.weight.delta >= 0.05, down: week.weight.delta <= -0.05 }">
            {{ formatDelta(Math.round(week.weight.delta * 10) / 10) }}
          </span>
        </div>
      </template>
    </div>

    <section class="detail">
      <h2>{{ selectedLabel }}</h2>
      <p v-if="!selectedWeights.length && !selectedMeals.length">Rien de noté ce jour-là.</p>
      <button v-for="weightLog in selectedWeights" :key="weightLog.id" type="button" class="weight-row" title="Modifier ou supprimer" @click="emit('editWeight', weightLog)">
        <span>{{ timeOf(weightLog) }}</span> <strong>{{ formatMeasure(weightLog.weight) }} kg</strong>
        <span v-if="weightLog.waistCm !== null">{{ formatMeasure(weightLog.waistCm) }} cm</span>
      </button>
      <MealList :meals="selectedMeals" hide-day @edit="emit('editMeal', $event)" />
    </section>
  </div>
</template>

<style lang="scss" scoped>
.calendar {
  display: flex;
  flex-direction: column;
  gap: 0.75rem;
}

.toolbar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 0.75rem;
}

.month {
  display: flex;
  align-items: center;
  gap: 0.5rem;

  strong { min-width: 9rem; text-align: center; }

  button {
    margin: 0;
    width: auto;
    padding: 0.25rem 0.75rem;
    background: transparent;
    border: 0;
    color: inherit;
    font-size: 1.25rem;
  }
}

.layers {
  display: flex;
  gap: 1rem;

  label { display: flex; align-items: center; gap: 0.4rem; margin: 0; font-size: 0.875rem; }
  input { width: 1.1rem; height: 1.1rem; margin: 0; }
}

.days {
  display: grid;
  grid-template-columns: repeat(7, minmax(0, 1fr));
  border-top: 1px solid var(--pico-muted-border-color);
  border-left: 1px solid var(--pico-muted-border-color);
}

.week-day, .day, .week-weight {
  border: 0;
  border-right: 1px solid var(--pico-muted-border-color);
  border-bottom: 1px solid var(--pico-muted-border-color);
}

.week-day {
  padding: 0.25rem 0;
  color: var(--pico-muted-color);
  font-size: 0.75rem;
  text-align: center;
}

.day {
  display: flex;
  flex-direction: column;
  align-items: stretch;
  gap: 0.1rem;
  min-height: 5rem;
  margin: 0;
  padding: 0.25rem;
  background: transparent;
  border-radius: 0;
  color: inherit;
  font-size: 0.8rem;
  text-align: left;

  &.outside { opacity: 0.4; }
  &.today .number { color: var(--pico-primary); font-weight: 700; }
  &.selected { box-shadow: inset 0 0 0 2px var(--pico-primary); }
}

.number { color: var(--pico-muted-color); font-size: 0.75rem; }

.weight {
  color: var(--pico-primary);
  font-weight: 600;
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

.meal {
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.week-weight {
  grid-column: 1 / -1;
  padding: 0.2rem 0.5rem;
  color: var(--pico-muted-color);
  font-size: 0.75rem;
  text-align: right;

  span { margin-left: 0.4rem; }
}

.up { color: var(--pico-del-color); }
.down { color: var(--pico-ins-color); }

.detail {
  margin: 0;

  h2 { margin: 0 0 0.25rem; font-size: 1rem; }
  p { margin: 0; color: var(--pico-muted-color); font-size: 0.875rem; }
}

.weight-row {
  display: flex;
  align-items: baseline;
  gap: 0.75rem;
  margin: 0;
  padding: 0.6rem 0.25rem;
  background: transparent;
  border: 0;
  border-bottom: 1px solid var(--pico-muted-border-color);
  border-radius: 0;
  color: inherit;
  font-size: 0.875rem;

  span { color: var(--pico-muted-color); }
}

// Téléphone : pas la place pour le texte, un trait par repas ; le détail est sous le calendrier.
@media (max-width: 768px) {
  .day { min-height: 3.75rem; }
  .meal { height: 0.25rem; border-radius: 0.125rem; background: var(--pico-muted-color); font-size: 0; }
}
</style>

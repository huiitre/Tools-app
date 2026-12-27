<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import type { Meal, MealInput, MealMoment } from '../types/meals.types'
import { MAX_DESCRIPTION_LENGTH, MOMENT_LABELS, MOMENTS, mealSuggestions } from '../utils/meals.utils'

// Saisie d'un repas, commune à la page de saisie et à la fenêtre de modification.
const props = defineProps<{
  eatenOn: string
  moment: MealMoment
  description: string
  // Repas déjà notés, d'où viennent les suggestions.
  meals: Meal[]
  submitLabel: string
  busy: boolean
}>()

const emit = defineEmits<{ (e: 'submit', input: MealInput): void }>()

const SUGGESTION_LIMIT = 6

const eatenOn = ref(props.eatenOn)
const moment = ref<MealMoment>(props.moment)
const description = ref(props.description)
const descriptionInput = ref<HTMLInputElement | null>(null)

const suggestions = computed(() => mealSuggestions(props.meals, description.value, SUGGESTION_LIMIT))
const canSubmit = computed(() => eatenOn.value !== '' && description.value.trim() !== '' && !props.busy)

// Pas au doigt : le clavier du téléphone cacherait les suggestions.
onMounted(() => {
  if (window.matchMedia('(pointer: fine)').matches) descriptionInput.value?.focus()
})

function submit() {
  if (canSubmit.value) emit('submit', { eatenOn: eatenOn.value, moment: moment.value, description: description.value.trim() })
}
</script>

<template>
  <form class="meal-form" @submit.prevent="submit">
    <div class="slot-row">
      <input v-model="eatenOn" type="date" aria-label="Jour" />
      <div class="moments">
        <button v-for="item in MOMENTS" :key="item" type="button" :class="{ active: moment === item }" :aria-pressed="moment === item" @click="moment = item">
          {{ MOMENT_LABELS[item] }}
        </button>
      </div>
    </div>

    <input
      ref="descriptionInput"
      v-model="description"
      type="text"
      autocomplete="off"
      placeholder="Qu'as-tu mangé ?"
      aria-label="Repas"
      :maxlength="MAX_DESCRIPTION_LENGTH"
    />

    <div v-if="suggestions.length" class="suggestions" aria-label="Repas déjà notés">
      <button v-for="suggestion in suggestions" :key="suggestion" type="button" @click="description = suggestion">{{ suggestion }}</button>
    </div>

    <button type="submit" :disabled="!canSubmit" :aria-busy="busy">{{ submitLabel }}</button>
  </form>
</template>

<style lang="scss" scoped>
.meal-form {
  display: flex;
  flex-direction: column;
  gap: 0.75rem;
  margin: 0;

  input, button { margin: 0; }
}

.slot-row {
  display: flex;
  flex-wrap: wrap;
  gap: 0.75rem;

  input { flex: 1 1 9rem; width: auto; min-width: 0; }
}

.moments {
  display: flex;
  flex: 1 1 10rem;
  gap: 0.25rem;

  button {
    flex: 1;
    width: auto;
    padding: 0.5rem 0.6rem;
    background: transparent;
    border: 1px solid transparent;
    color: var(--pico-muted-color);
    font-size: 0.875rem;

    &.active { border-color: var(--pico-primary); color: var(--pico-primary); }
  }
}

.suggestions {
  display: flex;
  flex-wrap: wrap;
  gap: 0.5rem;

  button {
    width: auto;
    max-width: 100%;
    padding: 0.35rem 0.6rem;
    overflow: hidden;
    background: transparent;
    border: 1px solid var(--pico-muted-border-color);
    color: inherit;
    font-size: 0.8rem;
    text-overflow: ellipsis;
    white-space: nowrap;
  }
}
</style>

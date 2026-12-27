<script setup lang="ts">
import { formatDay } from '../../shared/utils/dates'
import type { Meal } from '../types/meals.types'
import { MOMENT_LABELS } from '../utils/meals.utils'

// hideDay : tous les repas sont du même jour, déjà affiché au-dessus.
defineProps<{ meals: Meal[]; hideDay?: boolean }>()
const emit = defineEmits<{ (e: 'edit', meal: Meal): void }>()
</script>

<template>
  <div class="meal-list">
    <button v-for="meal in meals" :key="meal.id" type="button" title="Modifier ou supprimer" @click="emit('edit', meal)">
      <span class="when"><template v-if="!hideDay">{{ formatDay(meal.eatenOn) }} · </template>{{ MOMENT_LABELS[meal.moment] }}</span>
      <span class="what">{{ meal.description }}</span>
    </button>
  </div>
</template>

<style lang="scss" scoped>
.meal-list {
  display: flex;
  flex-direction: column;

  button {
    display: flex;
    flex-wrap: wrap;
    align-items: baseline;
    gap: 0.1rem 0.75rem;
    margin: 0;
    padding: 0.6rem 0.25rem;
    background: transparent;
    border: 0;
    border-bottom: 1px solid var(--pico-muted-border-color);
    border-radius: 0;
    color: inherit;
    font-size: 0.875rem;
    text-align: left;

    &:hover .what { color: var(--pico-primary); }
  }
}

.when { color: var(--pico-muted-color); white-space: nowrap; }
.what { min-width: 0; overflow-wrap: anywhere; }
</style>

<script setup lang="ts">
import EditEntryModal from '../../shared/components/EditEntryModal.vue'
import { useEntryAction } from '../../shared/useEntryAction'
import { useMealsStore } from '../store/meals.store'
import type { Meal, MealInput } from '../types/meals.types'
import MealForm from './MealForm.vue'

// Seule fenêtre pour modifier ou supprimer un repas, ouverte depuis toutes les vues.
const props = defineProps<{ meal: Meal }>()
const emit = defineEmits<{ (e: 'close'): void }>()

const store = useMealsStore()
const { busy, run } = useEntryAction()

async function save(input: MealInput) {
  if (await run(() => store.update(props.meal.id, input), 'Repas modifié', 'Modification impossible')) emit('close')
}

async function remove() {
  if (await run(() => store.remove(props.meal.id), 'Repas supprimé', 'Suppression impossible')) emit('close')
}
</script>

<template>
  <EditEntryModal title="Modifier le repas" :busy="busy" @close="emit('close')" @remove="remove">
    <MealForm
      :eaten-on="meal.eatenOn"
      :moment="meal.moment"
      :description="meal.description"
      :meals="store.meals"
      submit-label="Enregistrer"
      :busy="busy"
      @submit="save"
    />
  </EditEntryModal>
</template>

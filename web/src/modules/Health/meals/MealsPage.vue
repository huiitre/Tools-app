<script setup lang="ts">
import { ref } from 'vue'
import { dayKey } from '../shared/utils/dates'
import { useEntryAction } from '../shared/useEntryAction'
import MealForm from './components/MealForm.vue'
import MealList from './components/MealList.vue'
import MealModal from './components/MealModal.vue'
import { useMealsStore } from './store/meals.store'
import type { Meal, MealInput } from './types/meals.types'
import { nextSlot, type MealSlot } from './utils/meals.utils'

const RECENT_COUNT = 10
// Avant cette heure, le repas à noter est plutôt celui du midi.
const EVENING_HOUR = 17

const store = useMealsStore()
const { busy, run } = useEntryAction()
const edited = ref<Meal | null>(null)
const slot = ref<MealSlot>({ eatenOn: dayKey(new Date()), moment: new Date().getHours() < EVENING_HOUR ? 'MIDI' : 'SOIR' })
// Change à chaque repas enregistré : le formulaire repart vide, sur le repas suivant.
const formKey = ref(0)

async function save(input: MealInput) {
  if (!await run(() => store.create([input]), 'Repas enregistré', 'Enregistrement impossible')) return
  slot.value = nextSlot(input, dayKey(new Date()))
  formKey.value++
}
</script>

<template>
  <div class="meals-page">
    <MealForm
      :key="formKey"
      :eaten-on="slot.eatenOn"
      :moment="slot.moment"
      description=""
      :meals="store.meals"
      submit-label="Enregistrer"
      :busy="busy"
      @submit="save"
    />

    <p v-if="store.error">{{ store.error }} <a href="#" @click.prevent="store.reload()">Réessayer</a></p>
    <p v-else-if="!store.loaded" aria-busy="true">Chargement…</p>
    <section v-if="store.meals.length">
      <h2>Derniers repas</h2>
      <MealList :meals="store.meals.slice(0, RECENT_COUNT)" @edit="edited = $event" />
    </section>

    <MealModal v-if="edited" :meal="edited" @close="edited = null" />
  </div>
</template>

<style lang="scss" scoped>
.meals-page {
  display: flex;
  flex-direction: column;
  gap: 1.5rem;
  max-width: 28rem;
  margin: 0 auto;

  p { margin: 0; color: var(--pico-muted-color); }
}

h2 { margin: 0 0 0.25rem; font-size: 1rem; }
</style>

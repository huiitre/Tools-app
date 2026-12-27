<script setup lang="ts">
import { ref } from 'vue'
import WeightLogForm from './components/WeightLogForm.vue'
import WeightLogList from './components/WeightLogList.vue'
import WeightLogModal from './components/WeightLogModal.vue'
import { useEntryAction } from '../shared/useEntryAction'
import { useWeightLogsStore } from './store/weightLogs.store'
import type { WeightLog, WeightLogInput } from './types/weightLogs.types'

const store = useWeightLogsStore()
const { busy, run } = useEntryAction()
const edited = ref<WeightLog | null>(null)
// Change à chaque pesée enregistrée : le formulaire repart de la dernière, à l'heure du moment.
const formKey = ref(0)

async function save(input: WeightLogInput) {
  if (await run(() => store.create(input), 'Pesée enregistrée', 'Enregistrement impossible')) formKey.value++
}
</script>

<template>
  <div class="weight-page">
    <p v-if="!store.loaded && !store.error" aria-busy="true">Chargement…</p>
    <WeightLogForm
      v-else
      :key="`${formKey}-${store.loaded}`"
      :weight="store.latest?.weight ?? null"
      :waist-cm="null"
      submit-label="Enregistrer"
      :busy="busy"
      @submit="save"
    />

    <p v-if="store.error">{{ store.error }} <a href="#" @click.prevent="store.reload()">Réessayer</a></p>
    <section v-if="store.weightLogs.length">
      <h2>Dernières pesées</h2>
      <WeightLogList :weight-logs="store.weightLogs" :limit="5" @edit="edited = $event" />
    </section>

    <WeightLogModal v-if="edited" :weight-log="edited" @close="edited = null" />
  </div>
</template>

<style lang="scss" scoped>
.weight-page {
  display: flex;
  flex-direction: column;
  gap: 1.5rem;
  max-width: 28rem;
  margin: 0 auto;

  p { margin: 0; color: var(--pico-muted-color); }
}

h2 { margin: 0 0 0.25rem; font-size: 1rem; }
</style>

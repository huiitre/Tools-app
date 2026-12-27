<script setup lang="ts">
import EditEntryModal from '../../shared/components/EditEntryModal.vue'
import { useEntryAction } from '../../shared/useEntryAction'
import { useWeightLogsStore } from '../store/weightLogs.store'
import type { WeightLog, WeightLogInput } from '../types/weightLogs.types'
import WeightLogForm from './WeightLogForm.vue'

// Seule fenêtre pour modifier ou supprimer une pesée, ouverte depuis toutes les vues.
const props = defineProps<{ weightLog: WeightLog }>()
const emit = defineEmits<{ (e: 'close'): void }>()

const store = useWeightLogsStore()
const { busy, run } = useEntryAction()

async function save(input: WeightLogInput) {
  if (await run(() => store.update(props.weightLog.id, input), 'Pesée modifiée', 'Modification impossible')) emit('close')
}

async function remove() {
  if (await run(() => store.remove(props.weightLog.id), 'Pesée supprimée', 'Suppression impossible')) emit('close')
}
</script>

<template>
  <EditEntryModal title="Modifier la pesée" :busy="busy" @close="emit('close')" @remove="remove">
    <WeightLogForm
      :weight="weightLog.weight"
      :waist-cm="weightLog.waistCm"
      :log-date="weightLog.logDate"
      submit-label="Enregistrer"
      :busy="busy"
      @submit="save"
    />
    <small v-if="weightLog.notes">Note : {{ weightLog.notes }}</small>
  </EditEntryModal>
</template>

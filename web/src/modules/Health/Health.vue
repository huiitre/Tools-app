<script setup lang="ts">
import { onMounted } from 'vue'
import ModuleLayout from '@/components/ui/ModuleLayout.vue'
import ModuleNav from '@/components/ui/ModuleNav.vue'
import { useMealsStore } from './meals/store/meals.store'
import { useWeightLogsStore } from './weightLogs/store/weightLogs.store'

// Pesées et repas servent à plusieurs pages : chargés une fois à l'entrée du module.
onMounted(() => {
  useWeightLogsStore().ensureLoaded()
  useMealsStore().ensureLoaded()
})
</script>

<template>
  <ModuleLayout>
    <template #header><ModuleNav /></template>
  </ModuleLayout>
</template>

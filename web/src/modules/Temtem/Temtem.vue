<script setup lang="ts">
import { onMounted } from 'vue'
import ModuleLayout from '@/components/ui/ModuleLayout.vue'
import ModuleNav from '@/components/ui/ModuleNav.vue'
import { useTemtemdexStore } from '@/modules/Temtem/temtemdex/temtemdex.store'

// Catalogue (Temtem + types) partagé par plusieurs onglets : chargé une fois à l'entrée sur
// /temtem et gardé en mémoire, comme le Paldex côté Palworld.
onMounted(() => {
  useTemtemdexStore().ensureLoaded()
})
</script>

<template>
  <ModuleLayout>
    <template #header><ModuleNav /></template>
  </ModuleLayout>
</template>

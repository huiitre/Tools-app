<script setup lang="ts">
import ModuleNav from '@/components/ui/ModuleNav.vue'
import ValorantAccountSelect from '@/modules/Riot/valorant/components/ValorantAccountSelect.vue'
</script>

<template>
  <ModuleNav>
    <template #start><ValorantAccountSelect /></template>
  </ModuleNav>
</template>

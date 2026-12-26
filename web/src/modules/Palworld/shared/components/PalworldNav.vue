<script setup lang="ts">
import ModuleNav from '@/components/ui/ModuleNav.vue'
import PalworldConfigButton from './PalworldConfigButton.vue'
import PalworldServerPlayerSelector from '../../server/components/PalworldServerPlayerSelector.vue'
</script>

<template>
  <ModuleNav>
    <template #start><PalworldServerPlayerSelector /></template>
    <template #end><PalworldConfigButton /></template>
  </ModuleNav>
</template>
